using System;
using System.Linq;
using System.Numerics;
using AnoMech.Band;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private Guid dismissed, expandReview, loopSeen, requestedCard;
    private Guid reviewingPull;
    private long repeatAt, retryLimit;
    private int reviewTab, reviewStage;
    private bool commandLeave;

    internal void ConfirmLeave()
    {
        commandLeave = true;
        page = GlassPage.Home;
        IsOpen = true;
        BringToFront();
    }

    private void RepeatRound()
    {
        var game = Plugin.Game;
        if (pending != null || Plugin.Multiplayer.InSession || game.Zone != UmadZone.Instance) return;
        repeatAt = 0;
        retryLimit = Environment.TickCount64 + 12000;
        autoPullAfterReturn = true;
        if (game.ActiveScenario != null) Send("returnToOpening");
        page = GlassPage.Home;
        IsOpen = true;
    }

    private void TickRepeat()
    {
        var game = Plugin.Game;
        if (game == null || Plugin.Multiplayer == null) return;
        var now = Environment.TickCount64;
        var current = Plugin.BandSession?.Result?.Result;
        var mp = Plugin.Multiplayer;
        if (mp.PracticeChecks && IsOpen && page == GlassPage.Settings && settingsSection == 6 && mp.IsRunning &&
            game.ActiveScenario == null && reviewingPull != mp.Session.PullId && mp.Check.Revision != Guid.Empty)
        {
            mp.ConfirmReady(false, true);
            reviewingPull = mp.Session.PullId;
        }
        else if (reviewingPull != Guid.Empty && (!IsOpen || page != GlassPage.Settings || settingsSection != 6))
        {
            if (mp.Session.PullId == reviewingPull && mp.Check.Reviewing.Contains(mp.MyPeerId)) mp.ConfirmReady(false);
            reviewingPull = Guid.Empty;
        }
        if ((current?.Id ?? Guid.Empty) != loopSeen)
        {
            loopSeen = current?.Id ?? Guid.Empty;
            repeatAt = current is { End: RoundEnd.Drill, Room: false } && Options.QuickPractice && Options.ResultCard && IsOpen
                ? now + 6000 : 0;
        }
        if (!IsOpen || page != GlassPage.Home || confirm != null || commandLeave || game.Zone != UmadZone.Instance ||
            !Options.QuickPractice || !Options.ResultCard || pending != null || Plugin.Multiplayer.InSession) repeatAt = 0;
        if (nextArena > 0 && (game.Zone != UmadZone.Instance || mp.InSession || !IsOpen || commandLeave)) nextArena = 0;
        if (repeatAt > 0 && now >= repeatAt)
        {
            repeatAt = 0;
            dismissed = loopSeen;
            RepeatRound();
        }
        if (!autoPullAfterReturn) return;
        if (game.Zone == null || Plugin.Multiplayer.InSession || game.CountingDown || confirm != null || commandLeave ||
            now > retryLimit)
        {
            autoPullAfterReturn = false;
            return;
        }
        if (pending != null || plugin.Controls?.Busy != false || !game.CanPull || game.ActiveScenario != null) return;
        autoPullAfterReturn = false;
        Send("pull");
    }

    private void DrawCheck(MultiplayerManager mp)
    {
        var seated = mp.Session.ClaimedBy;
        var waiting = seated.Where(x => !mp.Check.Ready.Contains(x.Value)).Select(x => x.Key.ToString());
        ImGui.TextWrapped($"准备  {seated.Values.Count(mp.Check.Ready.Contains)}/{seated.Count}    AI 补位 {8 - seated.Count}    " +
            (mp.AllConfirmed ? "等待房主倒计时" : "等待 " + string.Join("、", waiting)));
        foreach (var (role, peer) in seated.OrderBy(x => x.Key))
        {
            var status = mp.Missing(peer) ? "连接中断 · 保留席位" : mp.Check.Reviewing.Contains(peer) ? "正在复盘" :
                mp.Check.Ready.Contains(peer) ? "已准备" : "未准备";
            ImGui.TextWrapped($"{RoomSeats[(int)role]}   {(peer == mp.MyPeerId ? "我" : mp.Session.NameOf(peer))}   {status}   " +
                (mp.Session.DebugBots.Contains(peer) ? "托管" : "手操") + (mp.Session.Protects(role) ? " · 无敌" : ""));
        }
        var ready = mp.Check.Ready.Contains(mp.MyPeerId);
        ImGui.BeginDisabled(!mp.IsConnected || mp.MyClaimedRole == null || !Plugin.Game.ZoneReady || mp.WaitingForEntry > 0);
        if (ImGui.Button(ready ? "撤回准备" : "我已准备", new Vector2(Width, 0)))
        {
            var revision = mp.Check.Revision;
            pending = () => { if (mp.Check.Revision == revision) mp.ConfirmReady(!ready); };
        }
        ImGui.EndDisabled();
    }

    internal void DrawOutcome(BandSession band)
    {
        var mp = Plugin.Multiplayer;
        var result = band.Result?.Result;
        var request = mp.Requester;
        var show = result != null && result.Id != dismissed && (Options.ResultCard || requestedCard == result.Id) &&
            result.End != RoundEnd.Stopped && (Plugin.Game.Zone == UmadZone.Instance || result.End == RoundEnd.Interrupted);
        if (!show && request == null) return;
        var view = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(view.WorkPos + view.WorkSize * new Vector2(.5f, .15f),
            ImGuiCond.FirstUseEver, new Vector2(.5f, 0));
        ImGui.SetNextWindowSize(new Vector2(Math.Min(29 * Em, view.WorkSize.X - 8), 0));
        ImGui.SetNextWindowSizeConstraints(new Vector2(1), view.WorkSize * .9f);
        Push();
        try
        {
            ImGui.SetNextWindowBgAlpha(.89f);
            var opened = ImGui.Begin("##IsshoniOutcome", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking |
                ImGuiWindowFlags.AlwaysAutoResize | (Options.LockOverlays ? ImGuiWindowFlags.NoMove : 0));
            try
            {
                if (!opened) return;
                if (request is Guid peer)
                {
                    var id = mp.Session.PullId;
                    ImGui.TextWrapped($"{RoomSeats[(int)mp.Session.RoleOf(peer)!.Value]} 建议重开。忽略将继续本轮。");
                    if (ImGui.Button("继续打")) pending = () => mp.DecideRestart(id, peer, false);
                    ImGui.SameLine();
                    if (ImGui.Button("全队返回准备")) pending = () => mp.DecideRestart(id, peer, true);
                }
                if (!show || result == null || band.Result is not { } review) return;
                ImGui.TextColored(Ice, $"{result.Title}   {RoundResult.Clock(result.Duration)}");
                Right(3 * Em);
                if (ImGui.SmallButton("收起")) { dismissed = result.Id; repeatAt = 0; }
                ImGui.TextWrapped($"{result.Entry}    我的记录 {review.Personal}    全队 {result.Count}" +
                    (!review.Complete ? " · 部分记录未收到" : review.Clean ? " · 零失误" : ""));
                if (page is not (GlassPage.Guide or GlassPage.Settings) || !IsOpen)
                {
                    if (result.Explanation.Length > 0) ImGui.TextWrapped(result.Explanation);
                    var hit = review.Deaths.FirstOrDefault(x => x.Seat == review.MySeat) ?? review.Deaths.FirstOrDefault(x => x.Seat == -1);
                    if (hit != null) DrawIncident(hit);
                }
                if (band.SaveFailed) ImGui.TextWrapped("本地写入失败，请在关闭插件前查看记录。");
                if (repeatAt > 0 && ImGui.Button($"取消连续练习  ·  {Math.Max(1,(repeatAt - Environment.TickCount64 + 999) / 1000)} 秒")) repeatAt = 0;
                ImGui.Separator();
                if (ImGui.Button("详细复盘"))
                {
                    dismissed = expandReview = result.Id;
                    reviewTab = reviewStage = 0;
                    OpenBand(6);
                }
                if (Plugin.Game.Zone != UmadZone.Instance || commandLeave || confirm != null) return;
                ImGui.BeginDisabled(pending != null || plugin.Controls?.Busy != false);
                ImGui.SameLine();
                if (mp.InSession)
                {
                    if (mp.IsHost && mp.CanReopenSetup && ImGui.Button("全队换段")) { IsOpen = true; page = GlassPage.Tools; confirm = "roomSetup"; }
                    if (mp.IsHost && mp.CanReopenSetup) ImGui.SameLine();
                    if (Plugin.Game.ActiveScenario != null && ImGui.Button(mp.IsHost ? "全队回准备" : "建议重开"))
                        Send("returnToOpening");
                    else if (Plugin.Game.ActiveScenario == null) ImGui.TextDisabled("等待全员重新准备");
                }
                else if (!result.Room)
                {
                    if (ImGui.Button(result.End == RoundEnd.Phase && result.Stage < 5 ? "下一阶段" : "换段"))
                    {
                        IsOpen = true;
                        page = GlassPage.Home;
                        dismissed = result.Id;
                        repeatAt = 0;
                        if (Plugin.Game.ActiveScenario != null) Send("returnToOpening");
                        if (result.End == RoundEnd.Phase && result.Stage < 5) nextArena = result.Stage + 1;
                    }
                    ImGui.SameLine();
                    if (PracticeGlass.Action("再练一次", Math.Min(Width, 7 * Em))) { dismissed = result.Id; RepeatRound(); }
                }
                ImGui.EndDisabled();
            }
            finally { ImGui.End(); }
        }
        finally { Pop(); }
    }

    private int nextArena;
    private void DrawReviews(BandSession session)
    {
        if (session.Reviews.Count == 0) { ImGui.TextDisabled("尚无练习记录。"); return; }
        ImGui.SetNextItemWidth(7 * Em);
        if (ImGui.BeginCombo("##phaseHistory", reviewStage == 0 ? "全部阶段" : $"P{reviewStage}"))
        {
            for (var s = 0; s <= 5; s++) if (ImGui.Selectable(s == 0 ? "全部阶段" : $"P{s}")) reviewStage = s;
            ImGui.EndCombo();
        }
        string[] tabs = ["我的记录", "全队时间线", "减伤与治疗"];
        var tabWidth = (Width - 2 * Gap) / 3;
        for (int i = 0; i < tabs.Length; i++)
        {
            if (i > 0) ImGui.SameLine();
            if (PracticeGlass.Choice(tabs[i], reviewTab == i, tabWidth)) reviewTab = i;
        }
        foreach (var r in session.Reviews)
        {
            var result = r.Result;
            if (reviewStage > 0 && !(result?.Start <= reviewStage && result.Stage >= reviewStage) && !r.Deaths.Any(x => x.Phase == reviewStage)) continue;
            ImGui.PushID(r.Date.Ticks.ToString());
            if (result?.Id == expandReview) { ImGui.SetNextItemOpen(true); expandReview = Guid.Empty; }
            if (ImGui.CollapsingHeader($"{r.Date:MM/dd HH:mm}   {r.Summary}"))
            {
                if (result != null)
                {
                    ImGui.TextWrapped(result.Explanation);
                    ImGui.TextWrapped($"{(result.Room ? "联机" : "单人")} · 真人 {r.Humans} / AI {8 - r.Humans} · " +
                        $"{(r.Assisted ? "含托管" : "手操")} · {(r.Protected ? "含保护" : "无保护")} · {r.Speed:F1} 倍速");
                    if (result.PracticeReduction is { } percent) ImGui.TextDisabled($"全队练习减伤 {percent}%");
                    if (result.AiTankReduction is > 0) ImGui.TextDisabled($"AI 双 T 额外减伤 {result.AiTankReduction}%");
                    if (r.Splits is { Length: > 0 }) ImGui.TextWrapped(string.Join("    ", r.Splits));
                    if (result.Enmity is { Length: > 0 } && ImGui.TreeNode("仇恨与换 T"))
                    {
                        ImGui.TextWrapped(result.Enmity);
                        ImGui.TreePop();
                    }
                }
                if (reviewTab == 2)
                {
                    ImGui.TextWrapped(r.Plan + "  ·  阶段参考时间");
                    if (r.Timing.Length == 0) ImGui.TextDisabled("没有可对照的技能。");
                    foreach (var row in r.Timing) ImGui.TextWrapped(row);
                }
                else
                {
                    if (r.MySeat < 0) ImGui.TextDisabled("旧记录未保存本人站位，显示全队。");
                    var events = r.Deaths.Where(d => reviewTab == 1 || r.MySeat < 0 || d.Seat == r.MySeat || d.Seat == -1)
                        .OrderBy(d => d.Seconds).ToArray();
                    if (events.Length == 0) ImGui.TextDisabled(r.Complete ? "没有对应失误记录。" : "本轮数据不完整。");
                    foreach (var d in events) DrawIncident(d);
                }
            }
            ImGui.PopID();
        }
    }
}
