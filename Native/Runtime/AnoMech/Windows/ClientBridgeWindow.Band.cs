using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using AnoMech.Band;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private readonly CancellationTokenSource bandLifetime = new();
    private readonly HttpClient bandHttp = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 12 * 1024 * 1024 };
    private Task<object>? import;
    private LogReport? report;
    private Draft? draft;
    private int fightIndex, phaseFilter = 1, seatFilter = -1;
    private string ffId = "", ffSecret = "", ffUrl = "", planName = "绝妖星 · 鸟野一套";
    private Plan? editing;
    private bool confirmDelete;
    private int newSkill, newJob = 40, newSeat = 3;
    private float newTime;
    private void OpenBand(int section)
    {
        if (section == 6 && Plugin.Multiplayer is { PracticeChecks: true } room && Plugin.Game.ActiveScenario == null)
            room.ConfirmReady(false, true);
        settingsSection = section;
        OpenSettings();
    }

    private int importStep;
    private bool importPreview;
    private void DrawHintToggles(int stage = 0, int seat = -2)
    {
        var cfg = Plugin.Config;
        if (PracticeGlass.Toggle("减伤提示", cfg.MitigationHints)) { cfg.MitigationHints = !cfg.MitigationHints; cfg.Save(); }
        if (PracticeGlass.Toggle("治疗提示", cfg.HealingHints)) { cfg.HealingHints = !cfg.HealingHints; cfg.Save(); }
        if (cfg.MitigationHints || cfg.HealingHints)
        {
            var game = Plugin.Game;
            if (stage == 0 && game.Opening?.Parameters.Scenario is Scenarios.Umad.UmadRun opening) stage = opening.StartingStage;
            var job = (int)(Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0);
            if (seat < 0) seat = seat == -1 && job is >= 19 and <= 42
                ? (int)Core.Game.Party.PartyPresets.SkipRoleForJob((byte)job) : (int)game.World.Party.PlayerRole;
            var spec = stage > 0 && !Plugin.Multiplayer.InSession ? Scenarios.Umad.UmadPracticeDirector.GetSliceSpec(stage,
                draftBound && practiceStage == stage ? PracticeSlice : 0) : default;
            ImGui.TextWrapped(Plan.MatchSummary(Plugin.BandSession?.Selected, stage, seat, job, cfg.MitigationHints, cfg.HealingHints,
                cfg.HideBandHints, cfg.VoiceHints, cfg.HintSeconds, spec.ShiftSeconds, spec.EndFightTime));
        }
        if (Plugin.BandSession?.Offered != null) ImGui.TextColored(Ice, "房主分享了战斗轴，请打开战斗轴查看。");
    }

    internal void DrawBandHint(BandSession band)
    {
        var cfg = Plugin.Config;
        if (cfg.HideBandHints || (!cfg.MitigationHints && !cfg.HealingHints)) return;
        var upcoming = band.Line.Next(cfg).Take(3).ToArray();
        if (upcoming.Length == 0) return;
        var view = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(view.WorkPos + view.WorkSize * new Vector2(.65f, .62f), ImGuiCond.FirstUseEver);
        Push();
        try
        {
            if (ImGui.Begin("##IsshoniHints", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize |
                ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking | (Options.LockOverlays ? ImGuiWindowFlags.NoMove : 0)))
            {
                foreach (var cue in upcoming)
                {
                    var seconds = cue.Time - band.Line.Now;
                    icons.Paint(PracticeIcon.Action, ImGui.GetCursorScreenPos(), Em * 1.5f, cue.Skill);
                    ImGui.Dummy(new Vector2(Em * 1.5f));
                    ImGui.SameLine();
                    ImGui.TextUnformatted(BandSession.Describe(cue));
                    ImGui.SameLine();
                    ImGui.TextColored(seconds <= 0 ? Mint : Ice, seconds <= 0 ? "现在" : $"{seconds:F1}s");
                }
            }
            ImGui.End();
        }
        finally { Pop(); }
    }

    private void Fetch(BandSession session, Func<LogsClient, CancellationToken, Task<object>> run)
    {
        if (import != null) return;
        session.Notice = "正在读取 FFLogs…";
        var token = bandLifetime.Token;
        import = Task.Run(() => run(new LogsClient(bandHttp), token), token);
    }
    private void CompleteImport()
    {
        if (import is not { IsCompleted: true } done || Plugin.BandSession is not { } session) return;
        import = null;
        try
        {
            switch (done.GetAwaiter().GetResult())
            {
                case Credentials pair:
                    BandStorage.Save(session.Vault, pair);
                    ffId = ffSecret = "";
                    session.Notice = "验证通过，凭据已为当前 Windows 用户加密保存。";
                    break;
                case LogReport loaded:
                    report = loaded;
                    draft = null;
                    fightIndex = 0;
                    session.Notice = $"找到 {loaded.Fights.Length} 场战斗，请选择绝妖星记录。";
                    break;
                case Draft preview:
                    draft = preview;
                    importStep = 1;
                    session.Notice = "请核对席位和阶段起点，点击预览后再保存。";
                    break;
            }
        }
        catch (InvalidDataException error) { session.Notice = error.Message; }
        catch (Exception) { session.Notice = "未能完成请求。请检查网络、凭据、报告格式与本地存储。"; }
    }

    private void DrawBandSettings(BandSession session)
    {
        var cfg = Plugin.Config;
        if (session.Notice.Length > 0) ImGui.TextWrapped(session.Notice);
        switch (settingsSection)
        {
            case 3:
                if (PracticeGlass.Toggle("发送练习日志到 ACT", cfg.ActBridge))
                {
                    cfg.ActBridge = !cfg.ActBridge;
                    session.ResetSpeech();
                    session.Act.Tick();
                    cfg.Save();
                }
                if (cfg.ActBridge)
                {
                    var link = session.Act;
                    ImGui.TextWrapped(link.Summary);
                    if (ImGui.CollapsingHeader("连接诊断与事件分组"))
                    {
                    ImGui.TextWrapped($"已确认 {link.Delivered}   队列 {link.Waiting}   丢弃或未确认 {link.Dropped}");
                    ImGui.TextWrapped(link.LastEvent is DateTime at ? $"最近确认  {at:HH:mm:ss}" : "本次连接尚未确认练习事件");
                    ImGui.TextWrapped("接收确认只代表日志已送达。触发器匹配和实际声音请在本机核对。");
                    if (ImGui.Button("测试连接")) link.Probe();
                    ImGui.SameLine();
                    ImGui.TextDisabled("本机 · Isshoni.ACT.dll");
                    ImGui.TextWrapped("仅发送练习事件，不发送聊天。按副本过滤的触发器仍需 ACT 识别当前副本。");
                    if ((cfg.ActLogGroups & 8) != 0 && Plugin.Game.Zone == Scenarios.Umad.UmadZone.Instance)
                    {
                        if (link.PartyStatus.Length != 0) ImGui.TextWrapped(link.PartyStatus);
                        if (ImGui.TreeNode("小队名单"))
                        {
                            var party = Plugin.Game.World.Party;
                            for (var i = 0; i < Plan.Seats.Length; i++)
                            {
                                var actor = party.Get(i);
                                var label = actor?.Proxy is { Exists: true } proxy
                                    ? $"{proxy.Name}   {proxy.EntityId:X8}" : "等待就位";
                                ImGui.TextUnformatted($"{i + 1}   {Plan.Seats[i]}   {label}");
                            }
                            ImGui.TreePop();
                        }
                    }
                    void Group(int bit, string title)
                    {
                        if (!PracticeGlass.Toggle(title, (cfg.ActLogGroups & bit) != 0)) return;
                        cfg.ActLogGroups ^= bit;
                        cfg.Save();
                    }
                    Group(1, "读条与技能");
                    Group(2, "状态与死亡");
                    Group(4, "点名与连线");
                    Group(8, "场地、小队名单、对象与动作时间轴");
                    if (PracticeGlass.Toggle("独立练习统计 · 伤害与有效治疗", cfg.ActStatistics))
                    { cfg.ActStatistics = !cfg.ActStatistics; cfg.Save(); }
                    if (cfg.ActStatistics && link.Meter.Length > 0) ImGui.TextDisabled(link.Meter);
                    }
                }
                else
                {
                    ImGui.TextWrapped("仅语音 · 本机 OverlayPlugin /ws · " + session.Voice.Status);
                    int port = cfg.ActPort;
                    if (ImGui.InputInt("端口", ref port)) { cfg.ActPort = Math.Clamp(port, 1, 65535); cfg.Save(); }
                }
                ImGui.Separator();
                ImGui.TextWrapped("绝妖星额外语音 · 已有同类触发器时建议关闭，避免重复。");
                if (PracticeGlass.Toggle("播报本人的战斗轴", cfg.VoiceHints)) { cfg.VoiceHints = !cfg.VoiceHints; session.ResetSpeech(); cfg.Save(); }
                if (PracticeGlass.Toggle("播报首领读条", cfg.VoiceCasts)) { cfg.VoiceCasts = !cfg.VoiceCasts; session.ResetSpeech(); cfg.Save(); }
                if (ImGui.Button("测试语音")) session.Speak("一休尼，语音测试");
                break;
            case 4: DrawImport(session); break;
            case 5: DrawPlans(session); break;
            case 6: DrawReviews(session);
                break;
        }
    }

    private static void DrawIncident(Incident item)
    {
        ImGui.Separator();
        var seat = item.Seat < 0 ? "全队" : $"{RoomSeats[item.Seat]}   {Incident.Direction(item.X, item.Z)}   X {item.X:F1} / Z {item.Z:F1}";
        ImGui.TextWrapped($"P{item.Phase}   {item.Seconds:F1}s   {seat}");
        ImGui.TextWrapped(item.Reason);
        if (item.ReferenceX is not float x || item.ReferenceZ is not float z) return;
        var here = new Vector2(item.X, item.Z);
        var goal = new Vector2(x, z);
        var radius = 3.2f * Em;
        var center = ImGui.GetCursorScreenPos() + new Vector2(radius + Em);
        var draw = ImGui.GetWindowDrawList();
        var actual = center + here * (radius / Math.Max(20, here.Length()));
        var target = center + goal * (radius / 20);
        var muted = ImGui.GetColorU32(Quiet);
        var accent = ImGui.GetColorU32(Ice);
        var warning = ImGui.GetColorU32(new Vector4(1, .54f, .42f, 1));
        draw.AddCircle(center, radius, muted, 48);
        draw.AddLine(center - new Vector2(radius, 0), center + new Vector2(radius, 0), muted);
        draw.AddLine(center - new Vector2(0, radius), center + new Vector2(0, radius), muted);
        draw.AddText(center - new Vector2(Em * .5f, radius + Em), muted, "北");
        draw.AddLine(actual, target, accent, 1.5f);
        draw.AddCircleFilled(actual, Em * .18f, warning);
        draw.AddCircle(target, Em * .26f, accent, 20, 2);
        ImGui.Dummy(new Vector2(2 * (radius + Em)));
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextColored(new Vector4(1, .54f, .42f, 1), "实点 · 判定时站位");
        ImGui.TextColored(Ice, $"空圈 · 鸟野参考位（{Incident.Direction(x, z)}）");
        ImGui.TextUnformatted($"X {x:F1} / Z {z:F1}");
        ImGui.TextUnformatted($"距参考位 {Vector2.Distance(here, goal):F1} 米");
        ImGui.EndGroup();
    }

    private void DrawImport(BandSession session)
    {
        var path = session.Vault;
        var saved = File.Exists(path);
        if (draft == null) importStep = 0;
        string[] steps = ["选择记录", "确认站位", "核对起点", "预览应用"];
        ImGui.TextColored(Ice, $"第 {importStep + 1} / 4 步   ·   {steps[importStep]}");
        if (import != null) ImGui.TextDisabled("正在读取，完成前可切换页面。");
        ImGui.BeginDisabled(import != null);
        if (importStep == 0)
        {
        if (draft != null && ImGui.Button("继续上次草稿")) importStep = 1;
        if (ImGui.CollapsingHeader(saved ? "凭据已保存 · 更换或清除" : "配置 API 凭据"))
        {
            ImGui.TextWrapped("在 FFLogs 的 API Clients 创建客户端。此处仅用于访问公开记录。");
            ImGui.InputText("Client ID", ref ffId, 128);
            ImGui.InputText("Client Secret", ref ffSecret, 256, ImGuiInputTextFlags.Password);
            if (ImGui.Button("验证并保存"))
            {
                var pair = new Credentials(ffId.Trim(), ffSecret.Trim());
                ffSecret = "";
                Fetch(session, async (client, ct) => { await client.Token(pair, ct); return pair; });
            }
            ImGui.SameLine();
            if (ImGui.Button("清除授权"))
            {
                try { File.Delete(path); ffId = ffSecret = ""; report = null; draft = null; session.Notice = "已清除本机凭据。"; }
                catch { session.Notice = "无法清除凭据文件。"; }
            }
        }
        ImGui.Separator();
        ImGui.SetNextItemWidth(Width);
        if (ImGui.InputTextWithHint("##report", "粘贴 FFLogs 报告地址", ref ffUrl, 1024))
        { report = null; draft = null; }
        ImGui.BeginDisabled(!saved);
        if (ImGui.Button("解析报告"))
        {
            var url = ffUrl;
            Fetch(session, async (client, ct) => await client.Report(url, BandStorage.Read(path), ct));
        }
        if (report is { } data)
        {
            static string Title(LogFight f) => $"#{f.Id}  {f.Name} · {(f.Kill ? "通关" : "未通关")}  {(f.End - f.Start) / 1000}s";
            ImGui.SetNextItemWidth(Width);
            if (ImGui.BeginCombo("##fight", Title(data.Fights[fightIndex])))
            {
                for (int i = 0; i < data.Fights.Length; i++)
                    if (ImGui.Selectable(Title(data.Fights[i]), i == fightIndex)) { fightIndex = i; draft = null; }
                ImGui.EndCombo();
            }
            if (ImGui.Button("提取技能与读条"))
            {
                var fight = data.Fights[fightIndex];
                Fetch(session, async (client, ct) => await client.Load(data, fight, BandStorage.Read(path), ct));
            }
        }
        ImGui.EndDisabled();
        }
        else if (draft is { } source)
        {
            if (ImGui.Button("上一步")) { importStep--; session.Notice = ""; }
            ImGui.SameLine();
            if (ImGui.Button("放弃导入")) { draft = null; importStep = 0; session.Notice = "已放弃导入，现有战斗轴未修改。"; }
            if (importStep == 1)
            {
            for (int i = 0; i < source.Actors.Length; i++)
            {
                var actor = source.Actors[i];
                var role = source.Roles[i];
                ImGui.SetNextItemWidth(6 * Em);
                if (ImGui.BeginCombo("##role" + i, role < 0 ? "忽略" : RoomSeats[role]))
                {
                    for (int j = -1; j < 8; j++)
                        if ((j < 0 || Plan.Fits(j, actor.Job)) && ImGui.Selectable(j < 0 ? "忽略" : RoomSeats[j], role == j)) source.Roles[i] = j;
                    ImGui.EndCombo();
                }
                ImGui.SameLine();
                ImGui.TextUnformatted(actor.Name + " · " + Plan.Jobs[actor.Job]);
            }
            var roles = source.Roles.Where(r => r >= 0).ToArray();
            var unique = roles.Length > 0 && roles.Distinct().Count() == roles.Length;
            if (!unique) ImGui.TextWrapped("至少分配一名队员，每个席位只能分配一次。");
            ImGui.BeginDisabled(!unique);
            if (ImGui.Button("下一步 · 核对阶段")) importStep = 2;
            ImGui.EndDisabled();
            }
            else if (importStep == 2)
            {
            ImGui.TextWrapped("核对每阶段开始秒数，-1 表示该阶段未进入或未识别。缺失时请手动填写。");
            for (int i = 1; i < 5; i++)
                ImGui.InputFloat($"P{i + 1} 起点", ref source.Starts[i], .1f, 1f, "%.2f");
            ImGui.InputText("方案名", ref planName, 64);
            if (ImGui.Button("预览战斗轴"))
            {
                try { editing = source.Compile(planName); importPreview = true; phaseFilter = editing.Cues[0].Phase; seatFilter = -1; settingsSection = 5; session.Notice = "预览中，尚未应用。"; }
                catch (InvalidDataException e) { session.Notice = e.Message; }
            }
            }
        }
        ImGui.EndDisabled();
    }
}
