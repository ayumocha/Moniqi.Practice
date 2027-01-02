using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Band;

internal record Incident(int Phase, float Seconds, int Seat, float X, float Z, string Reason)
{
    internal static string Direction(float x, float z)
    {
        if (Math.Abs(x) < .1f && Math.Abs(z) < .1f) return "场中";
        return (x <= -.1f ? "西" : x >= .1f ? "东" : "") + (z <= -.1f ? "北" : z >= .1f ? "南" : "");
    }
    public float? ReferenceX { get; init; }
    public float? ReferenceZ { get; init; }
    internal bool Valid => (ReferenceX == null && ReferenceZ == null ||
        ReferenceX is >= -50 and <= 50 && ReferenceZ is >= -50 and <= 50 && Seat >= 0) &&
        Phase is >= 1 and <= 5 && Seconds is >= 0 and <= 3600 && Seat is >= -1 and <= 7 &&
        float.IsFinite(X) && float.IsFinite(Z) && Reason is { Length: > 0 and <= 240 };
}

internal sealed class BandSession : IDisposable
{
    private readonly Game game;
    internal readonly ActLink Act;
    internal readonly ActVoice Voice = new();
    internal readonly Timeline Line = new();
    internal readonly string DirectoryPath;
    internal string Vault => Path.Combine(DirectoryPath, "fflogs.dat");
    internal readonly List<Plan> Plans = [];
    internal readonly List<PullReview> Reviews = [];
    internal Plan? Selected => Plans.FirstOrDefault();
    internal Plan? Offered;
    internal string Notice = "";
    private readonly List<Incident> incidents = [];
    private readonly List<string> results = [];
    private Plan? current;
    private bool running;
    private Guid pullId;
    private SessionMode mode;
    private int startStage, slice, mySeat;
    private readonly List<string> splits = [];
    private float origin, lastElapsed, splitStart;
    private int splitPhase, humans;
    private void CaptureSplit(float at)
    {
        if (splitPhase > 0 && splits.Count < 5)
            splits.Add($"P{splitPhase}  {RoundResult.Clock(at - splitStart)}");
        splitStart = at;
    }
    private bool protectedRun, assistedRun, engaged;
    internal PullReview? Result { get; private set; }
    internal bool HasResult => Result != null && !running;
    internal float Seconds => HasResult ? Result!.Result!.Duration : Math.Max(0, game.Events.Elapsed - origin);
    internal bool Running => running;
    internal bool SaveFailed { get; private set; }
    internal void ClearCard() => Result = null;
    private int phase, seat, job;
    private UmadRun? observed;
    private uint lastCast;
    private float lastCastAt;
    private Guid roomId;
    private bool lostConnection;
    internal void CloseHostPull()
    {
        if (mode == SessionMode.Host) Settle(game.LastRun, false);
    }
    internal void MarkDisconnected() { if (running) lostConnection = true; }
    internal bool Live => running && phase > 0 && !game.Paused;
    internal BandSession(Game game, string directory)
    {
        this.game = game;
        Act = new(game);
        DirectoryPath = directory;
        try
        {
            if (Read<Plan[]>("plans") is { } plans) Plans.AddRange(plans.Where(p => p?.Valid == true).Take(24));
            if (Read<PullReview[]>("history") is { } history)
                Reviews.AddRange(history.Where(r => r?.Deaths != null && r.Timing != null && r.Result?.Valid != false && r.Deaths.All(d => d?.Valid == true)).Take(64));
        }
        catch (Exception) { Notice = "未能读取本地战斗轴或复盘。"; }
        game.RunStarted += Start;
        game.RunFinished += Finish;
        game.RunRetired += Retire;
        game.MechanicFailed += Failure;
        game.PartyMemberKilled += Killed;
        game.PracticeDeathPrevented += Protected;
        game.PracticeResolved += Resolved;
        game.World.Raidboss.Windup += Windup;
    }
    private T? Read<T>(string key)
    {
        var path = Path.Combine(DirectoryPath, key + ".json");
        return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllBytes(path)) : default;
    }
    private void Persist(string key, object data)
    {
        try { BandStorage.Write(Path.Combine(DirectoryPath, key + ".json"), JsonSerializer.SerializeToUtf8Bytes(data)); }
        catch (Exception) { SaveFailed = true; Notice = "本次更改仅在内存中保留，本地保存失败。"; }
    }
    internal void Apply(Plan plan)
    {
        if (!plan.Valid) return;
        Plans.RemoveAll(p => p.Name == plan.Name);
        Plans.Insert(0, plan);
        if (Plans.Count > 24) Plans.RemoveAt(24);
        Notice = running ? "已保存，下轮开始使用。" : "已应用，下次开战时按本人的职业与席位匹配。";
        Persist("plans", Plans);
    }
    internal void Delete(Plan plan)
    {
        Plans.Remove(plan);
        Persist("plans", Plans);
    }
    private void Start(RunScenarioParams p, bool local)
    {
        Settle(game.LastRun, true);
        Result = null;
        if (game.ActiveScenario is not UmadRun run) return;
        mode = game.Mode ?? SessionMode.Local;
        pullId = mode == SessionMode.Local ? Guid.NewGuid() : Plugin.Multiplayer.Session.PullId;
        if (pullId == Guid.Empty) pullId = Guid.NewGuid();
        startStage = run.StartingStage;
        slice = run.PracticeSlice;
        mySeat = (int)game.World.Party.PlayerRole;
        origin = lastElapsed = splitStart = 0;
        humans = mode == SessionMode.Local ? 1 : Plugin.Multiplayer.Session.ClaimedBy.Count;
        splits.Clear();
        splitPhase = 0;
        protectedRun = assistedRun = engaged = lostConnection = false;
        observed = run;
        run.Penalty += OnPenalty;
        incidents.Clear();
        results.Clear();
        current = Selected;
        running = true;
        phase = 0;
        lastCast = 0;
        game.World.Raidboss.Request();
    }
    private void Retire(ScenarioSession session) => Settle(session, true);
    private void ClosePhase()
    {
        if (phase == 0) return;
        foreach (var cue in Line.Selected.Where(c => c.Time <= Line.Now))
        {
            var result = Line.Actual.TryGetValue(cue, out var at) ? $"偏差 {at - cue.Time:+0.0;-0.0;0.0} 秒" : "未匹配到释放";
            results.Add($"P{phase}  {cue.Time:F1}s   {Plan.Seats[cue.Seat]}   {Skill(cue.Skill)}   {result}");
        }
    }
    private void Finish(bool clean)
    {
        if (mode != SessionMode.Peer) Settle(game.LastRun, false);
    }
    internal void ReceiveResult(RoundResult result)
    {
        if (mode != SessionMode.Peer || !running || !result.Valid || !result.Room || result.Id != pullId) return;
        Settle(game.LastRun, false, result);
    }
    private void Settle(ScenarioSession? session, bool retired, RoundResult? remote = null)
    {
        if (!running || observed is not { } run) return;
        var reason = run.TerminalReason;
        if (run.PullOrigin is float began) origin = began;
        if (run.Stage == startStage && run.PracticeSlice > 0) slice = run.PracticeSlice;
        var outcome = RoundResult.Resolve(run.Cleared, run.DrillCompleted, slice, session?.WipeTime != null,
            reason, mode == SessionMode.Peer || lostConnection);
        var at = session?.WipeTime ?? run.TerminalTime ?? (retired ? lastElapsed : game.Events.Elapsed);
        var result = remote ?? new RoundResult(pullId, outcome, startStage, run.Stage, slice,
            Math.Max(0, at - origin), incidents.Count, mode != SessionMode.Local, reason ?? "") { PracticeReduction = run.PracticeReduction, AiTankReduction = run.AiTankReduction, Enmity = string.Join('\n', run.ThreatReview) };
        CaptureSplit(result.Duration);
        StopObserving();
        running = false;
        ResetSpeech();
        ClosePhase();
        phase = 0;
        if (remote == null && !engaged && run.PullOrigin == null && incidents.Count == 0 && !result.Finished && reason == null) return;
        var review = new PullReview(DateTime.Now, current?.Name ?? "未选战斗轴", incidents.ToArray(), results.ToArray())
        {
            Result = result, MySeat = mySeat, Splits = splits.ToArray(), Humans = humans, Protected = protectedRun, Assisted = assistedRun, Speed = game.EventTimeScale
        };
        Reviews.Insert(0, review);
        Result = review;
        if (mode == SessionMode.Host) Plugin.Multiplayer.SendResult(result);
        if (Reviews.Count > 64) Reviews.RemoveAt(64);
        Persist("history", Reviews);
    }
    internal static string Skill(uint skill)
    {
        try { return Natives.Data.ActionName(skill); }
        catch { return skill.ToString(); }
    }
    private void Failure(string reason) => Record(-1, reason);
    private void Protected(PartyRole role, string cause) => Record((int)role, "无敌保护 · " + ImpactReason(cause));
    private void Killed(PartyRole role, string reason, uint? action, ushort? status) => Record((int)role, ImpactReason(reason));

    internal static string ImpactReason(string cause)
    {
        if (cause.Contains(" players in stack", StringComparison.Ordinal))
            return "分摊人数不足，被波及 · " + cause.Replace(" players in stack", " 人");
        if (cause.Contains("a tower taken by fewer than two", StringComparison.Ordinal))
            return cause.Replace("a tower taken by fewer than two", "双人塔人数不足，全队受到伤害");
        return cause;
    }
    private void StopObserving()
    {
        if (observed != null) observed.Penalty -= OnPenalty;
        observed = null;
    }
    private void OnPenalty(PartyRole role, Vector3 at, string cause, Vector2? reference)
        => Record((int)role, cause, at, reference);
    private void Record(int role, string cause, Vector3? at = null, Vector2? reference = null)
    {
        if (!running || game.Mode == SessionMode.Peer || game.ActiveScenario is not UmadRun run || string.IsNullOrWhiteSpace(cause)) return;
        var pos = at ?? (role >= 0 ? game.World.Party.Get(role)?.Position ?? default : default);
        var item = new Incident(run.Stage, Math.Max(0, game.Events.Elapsed - (run.PullOrigin ?? origin)), role, pos.X, pos.Z, cause[..Math.Min(240, cause.Length)])
            { ReferenceX = reference?.X, ReferenceZ = reference?.Y };
        if (!Receive(item)) return;
        if (game.Mode == SessionMode.Host) Plugin.Multiplayer.SendIncident(item);
    }
    internal bool Receive(Incident item)
    {
        if (!running || item?.Valid != true || incidents.Count >= 256 || incidents.Contains(item)) return false;
        incidents.Add(item);
        return true;
    }
    private void Resolved(PlayerAction action)
    {
        if (!Live || Plan.Category(action.ActionId) == 0) return;
        int target = -1;
        for (int i = 0; i < 8; i++)
            if (game.World.Party.Get(i)?.EntityId == action.TargetId) { target = i; break; }
        Line.Resolve(action.ActionId, target);
    }
    private void Windup(uint skill)
    {
        if (!Live || skill == lastCast && game.Events.Elapsed - lastCastAt < 1) return;
        lastCast = skill;
        lastCastAt = game.Events.Elapsed;
        Line.Align(skill);
        if (Plugin.Config.VoiceCasts && Skill(skill) is { Length: > 0 } name && name != skill.ToString())
            Speak(name);
    }
    internal void Speak(string text)
    {
        if (Plugin.Config.ActBridge) Act.Speak(text);
        else Voice.Speak(Plugin.Config.ActPort, text);
    }
    internal void ResetSpeech()
    {
        Voice.Reset();
        Act.Silence();
    }
    internal void Tick()
    {
        Act.Tick();
        var mp = Plugin.Multiplayer;
        var room = mp.InSession ? mp.Session.HostId : Guid.Empty;
        if (game.Zone == null && Result?.Result?.End != RoundEnd.Interrupted) Result = null;
        if (roomId != room) { Offered = null; roomId = room; }
        if (!running || game.ActiveScenario is not UmadRun run) return;
        lastElapsed = game.Events.Elapsed;
        if (run.ClockReady && !engaged)
        {
            engaged = true;
            origin = run.PullOrigin ?? run.StageStart;
            slice = run.PracticeSlice;
            mySeat = (int)game.World.Party.PlayerRole;
        }
        if (engaged && splitPhase != run.Stage)
        {
            CaptureSplit(Seconds);
            splitPhase = run.Stage;
        }
        protectedRun |= mode == SessionMode.Local ? game.GodMode : mp.MySeatProtected;
        assistedRun |= mode == SessionMode.Local ? Plugin.ActiveControls?.LocalAi == true : mp.DebugBotControlled;
        if (mode != SessionMode.Peer && (game.LastRun is { Paused: true } || run.DrillCompleted ||
            run.Cleared || run.TerminalReason != null)) { Finish(false); return; }
        if (game.Paused) return;
        var cfg = Plugin.Config;
        if (current != null || cfg.VoiceCasts) game.World.Raidboss.Request();
        if (!run.ClockReady) return;
        var role = (int)game.World.Party.PlayerRole;
        var playerJob = (int)(game.World.Party.Player?.Proxy?.ClassJob ?? 0);
        if (phase != run.Stage || seat != role || job != playerJob)
        {
            ResetSpeech();
            ClosePhase();
            phase = run.Stage;
            seat = role;
            job = playerJob;
            Line.Begin(current, phase, seat, job, run.ReferenceOffset);
        }
        Line.Tick(game.Events.Elapsed - run.StageStart + run.ReferenceOffset);
        if (cfg.VoiceHints)
            foreach (var cue in Line.Next(cfg))
                if (Line.First(cue)) Speak(Describe(cue));
    }
    internal static string Describe(Cue c) => Skill(c.Skill) +
        (c.Target >= 0 && c.Target != c.Seat ? "  " + Plan.Seats[c.Target] : "");
    public void Dispose()
    {
        StopObserving();
        game.RunStarted -= Start;
        game.RunFinished -= Finish;
        game.RunRetired -= Retire;
        game.MechanicFailed -= Failure;
        game.PartyMemberKilled -= Killed;
        game.PracticeDeathPrevented -= Protected;
        game.PracticeResolved -= Resolved;
        game.World.Raidboss.Windup -= Windup;
        Act.Dispose();
        Voice.Dispose();
    }
}
