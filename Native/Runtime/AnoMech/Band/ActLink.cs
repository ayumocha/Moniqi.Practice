using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnoMech.Core.Game;
using Moniqi.Control.Protocol;

namespace AnoMech.Band;

// All mutable state belongs to the framework thread. The worker receives only detached data.
internal sealed class ActLink : IDisposable
{
    private readonly Game game;
    private readonly ActLogMapper mapper = new();
    private readonly Queue<(long time, string value)> rows = new(), speech = new();
    private readonly string client = Guid.NewGuid().ToString("N");
    private long seq, nextSend, nextStats, nextRoster;
    private uint[]? lastRoster;
    internal string PartyStatus { get; private set; } = "";
    internal static uint[]? Roster(Game game)
    {
        if (game.Zone?.TerritoryId != 1363 || game.Opening is not { Ready: true } && game.ActiveScenario == null)
            return null;
        var ids = new uint[8];
        for (var i = 0; i < ids.Length; i++)
        {
            if (game.World.Party.Get(i)?.Proxy is not { Exists: true } proxy) return null;
            ids[i] = proxy.EntityId;
        }
        return ActBatch.ValidRoster(ids) ? ids : null;
    }
    private int zone, next, groups;
    private bool enabled, closing, stats, meterStopped;
    private int closingZone;
    private string? pull;
    private ActBatch? sent;
    private Task<ActAck>? pending;
    private CancellationTokenSource? cancel;
    internal string Status { get; private set; } = "未连接";
    internal string Meter { get; private set; } = "";
    internal DateTime? LastEvent { get; private set; }
    internal int Waiting => rows.Count + (pending != null ? sent?.lines.Length ?? 0 : 0);
    internal string Summary => Status != "已连接" ? Status :
        Dropped > 0 ? $"已连接 · {Dropped} 条未确认，请查看诊断" :
        game.ActiveScenario == null ? "已连接，等待练习" :
        Delivered == 0 ? "已连接，等待首条事件确认" : $"接收端已确认 {Delivered} 条事件";
    internal int Delivered { get; private set; }
    internal int Dropped { get; private set; }
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    internal ActLink(Game game)
    {
        this.game = game;
        game.World.Raidboss.LineAdded += Add;
        game.RunStarting += Start;
        game.RunRetired += Retire;
        game.RunFinished += Finish;
        game.InstanceExited += Exit;
    }

    private void Start(RunScenarioParams p, bool local)
    {
        Reset();
        zone = (int)(game.Zone?.TerritoryId ?? 0);
        if (!ActBatch.Supported(zone)) zone = 0;
        if (zone != 0 && Plugin.Config.ActBridge)
        {
            game.World.Raidboss.Request();
            if ((Plugin.Config.ActLogGroups & 8) != 0) Enqueue(ActLogMapper.Combat(true));
        }
    }
    private void Retire(ScenarioSession session) => Exit();
    private void Finish(bool _) => Exit();
    private void Exit()
    {
        if (zone == 0) return;
        closingZone = zone;
        zone = 0;
        speech.Clear();
        Dropped += rows.Count;
        rows.Clear();
        if (enabled && (groups & 8) != 0) Enqueue(ActLogMapper.Combat(false));
        mapper.Clear();
        closing = enabled;
        nextSend = nextStats = 0;
    }
    private void Reset()
    {
        cancel?.Cancel();
        cancel?.Dispose();
        cancel = null;
        pending = null;
        sent = null;
        speech.Clear();
        rows.Clear();
        mapper.Clear();
        pull = null;
        LastEvent = null;
        next = Delivered = Dropped = 0;
        Meter = "";
        meterStopped = false;
        nextSend = nextStats = nextRoster = 0;
        closing = false;
    }
    private string? Name(uint id)
    {
        if (id is 0 or 0xE0000000) return null;
        for (int i = 0; i < 8; i++)
            if (game.World.Party.Get(i) is { } member && member.EntityId == id)
                return member.Proxy?.Name is { Length: > 0 } name ? name : Plan.Seats[i];
        return null;
    }
    private void Add(string line)
    {
        if (zone == 0 || !Plugin.Config.ActBridge || Plugin.Config.ActLogGroups == 0) return;
        if (mapper.Convert(line, zone, Plugin.Config.ActLogGroups, Name) is not { } mapped) return;
        Enqueue(mapped);
        if (mapper.Extra(mapped) is { } extra && ActBatch.ValidLine(extra)) Enqueue(extra);
    }
    private void Enqueue(string mapped)
    {
        if (rows.Count >= 512) { rows.Dequeue(); Dropped++; }
        rows.Enqueue((Environment.TickCount64, mapped));
    }
    internal void Probe() => nextSend = nextRoster = 0;
    internal void Silence() => speech.Clear();
    internal void Speak(string text)
    {
        if (speech.Count < 4 && !string.IsNullOrWhiteSpace(text))
            speech.Enqueue((Environment.TickCount64, text[..Math.Min(96, text.Length)]));
        Probe();
    }
    internal void Tick()
    {
        var cfg = Plugin.Config;
        if (!cfg.ActBridge)
        {
            if (enabled) { Reset(); enabled = false; lastRoster = null; PartyStatus = ""; Status = "未连接"; }
            return;
        }
        if (enabled && groups != cfg.ActLogGroups) { Dropped += rows.Count; rows.Clear(); }
        groups = cfg.ActLogGroups;
        enabled = true;
        if (zone != 0 && groups != 0) game.World.Raidboss.Request();
        long now = Environment.TickCount64;
        if (pending != null)
        {
            if (!pending.IsCompleted) return;
            var ack = pending.GetAwaiter().GetResult();
            pending = null;
            cancel!.Dispose();
            cancel = null;
            if (ack.status != "ok")
            {
                Dropped += sent!.lines.Length;
                Status = ack.status switch
                {
                    "busy" => "ACT 正在接收另一个游戏客户端",
                    "missing" => "未连接，请在 ACT 加载 Isshoni.ACT.dll",
                    _ => "接收未确认，请检查 ACT 接收页和版本"
                };
                nextSend = now + 1500;
            }
            else
            {
                Status = "已连接";
                Delivered += ack.accepted;
                if (ack.accepted > 0) LastEvent = DateTime.Now;
                if (sent!.roster is { } roster)
                {
                    lastRoster = roster.Length == 0 ? null : roster;
                    PartyStatus = roster.Length == 0 ? "" : ack.partySubmitted
                        ? "已向 ACT 提交 8 人小队名单"
                        : "名单未确认，请检查 ACT 接收插件版本";
                }
                if (sent!.page is { } page)
                {
                    pull = page.pull;
                    next = Math.Clamp(ack.next, 0, page.count);
                    Meter = ack.meter switch
                    {
                        "error" => "统计失败", "partial" => "部分缺失", "cleared" => "已清除",
                        _ => $"已确认 {next} 条"
                    };
                    meterStopped = ack.meter is "error" or "cleared" || page.ended && next == page.count;
                    if (meterStopped) closing = false;
                    else if (closing && next < page.count) nextStats = 0;
                }
                if (sent.close) closing = false;
            }
            sent = null;
        }
        if (now < nextSend) return;
        while (rows.TryPeek(out var r) && now - r.time > 1500) { rows.Dequeue(); Dropped++; }
        while (speech.TryPeek(out var s) && now - s.time > 1500) speech.Dequeue();
        PracticeActPage? data = null;
        if (stats && !cfg.ActStatistics) Meter = "";
        stats = cfg.ActStatistics;
        if (stats && !meterStopped && (zone != 0 || closing && pull != null) && now >= nextStats)
        {
            data = game.World.SimEvents.Meter.Act.Read(pull, next);
            if (data != null && closing && zone == 0 && data.pull != pull) data = null;
            if (data != null && (!ActBatch.Supported(data.zone) || zone != 0 && data.zone != zone ||
                data.pull == pull && data.hits.Length == 0 && !data.ended)) data = null;
            nextStats = now + 250;
        }
        uint[]? rosterChange = null;
        if (now >= nextRoster)
        {
            bool force = nextRoster == 0;
            nextRoster = now + 500;
            if (game.Zone?.TerritoryId != 1363 || (groups & 8) == 0)
            {
                if (lastRoster != null && zone == 0 && !closing) rosterChange = [];
                else if (zone != 0 && zone != 1363) { lastRoster = null; PartyStatus = ""; }
            }
            else if (Roster(game) is { } roster && (force || !roster.AsSpan().SequenceEqual(lastRoster)))
                rosterChange = roster;
        }
        if (rosterChange == null && !closing && rows.Count == 0 && speech.Count == 0 && data == null && nextSend != 0 && now < heartbeat) return;
        var lines = new List<string>();
        int size = 0;
        while (lines.Count < 32 && rows.TryPeek(out var row) && size + row.value.Length <= 15000)
        {
            size += row.value.Length;
            lines.Add(rows.Dequeue().value);
        }
        sent = new ActBatch { client = client, seq = ++seq, zone = rosterChange != null ? 1363 : zone != 0 ? zone : closingZone, roster = rosterChange, lines = lines.ToArray(),
            created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), page = data, close = closing && data == null,
            speech = speech.TryDequeue(out var voice) ? voice.value : null };
        var token = (cancel = new CancellationTokenSource(1800)).Token;
        var batch = sent;
        pending = Task.Run(() => Exchange(batch, ActBatch.Pipe, token));
        nextSend = now + 45;
        heartbeat = now + 1800;
    }
    private long heartbeat;

    internal static async Task<ActAck> Exchange(ActBatch batch, string pipeName, CancellationToken token)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(400, token).ConfigureAwait(false);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(batch, Json);
            if (bytes.Length > 131072) throw new InvalidDataException();
            await pipe.WriteAsync(BitConverter.GetBytes(bytes.Length), token).ConfigureAwait(false);
            await pipe.WriteAsync(bytes, token).ConfigureAwait(false);
            var prefix = new byte[4];
            await pipe.ReadExactlyAsync(prefix, token).ConfigureAwait(false);
            int count = BitConverter.ToInt32(prefix);
            if (count is < 1 or > 4096) throw new InvalidDataException();
            var body = new byte[count];
            await pipe.ReadExactlyAsync(body, token).ConfigureAwait(false);
            var reply = JsonSerializer.Deserialize<ActAck>(body, Json);
            if (reply == null || reply.client != batch.client || reply.seq != batch.seq ||
                reply.status == "ok" && reply.accepted != batch.lines.Length) throw new InvalidDataException();
            return reply;
        }
        catch (Exception ex)
        {
            return new ActAck { status = ex is TimeoutException or UnauthorizedAccessException ? "missing" : "error" };
        }
    }
    public void Dispose()
    {
        game.World.Raidboss.LineAdded -= Add;
        game.RunStarting -= Start;
        game.RunRetired -= Retire;
        game.RunFinished -= Finish;
        game.InstanceExited -= Exit;
        Reset();
    }
}
