using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Scenarios.Umad;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

internal static partial class MechanicTeachingOverlay
{
    internal static string DrillName(UmadDrillSliceSpec spec) => (spec.Stage, spec.SliceIndex) switch
    {
        (_, 0) => "从头练习",
        (1, 1) => "连线冰火",
        (1, 2) => "激光与传毒",
        (1, 3) => "二神像黑泥",
        (1, 4) => "三神像传送箭头",
        _ => spec.ShortLabel.TrimStart('①', '②', '③', '④')
    };

    internal static void ApplyMode(Game game, int mode, bool freeze)
    {
        var teaching = game.World.Teaching;
        switch (mode)
        {
            case 1: SetPureManualMode(game, teaching); break;
            case 2: SetWatchCueMode(game, teaching); break;
            case 3: SetAiDemoMode(game, teaching); break;
            default: return;
        }
        teaching.PauseOnMistake = freeze;
    }

    internal static (string Headline, string? Count) DescribeFailure(string message)
    {
        var end = message.IndexOf(" players in stack", StringComparison.Ordinal);
        if (end < 0) return (message, null);
        int start = end;
        while (start > 0 && (char.IsAsciiDigit(message[start - 1]) || message[start - 1] == '/')) start--;
        var pair = message[start..end].Split('/');
        return pair.Length == 2 && int.TryParse(pair[0], out var actual) &&
            int.TryParse(pair[1], out var needed) && actual < needed
            ? ("分摊人数不足", $"{actual} / {needed} 人") : (message, null);
    }

    internal static void DrawCombat(Game game, TeachingOverlaySnapshot snapshot, bool book,
        Action openGuide, Action tools, Action coach)
    {
        var teaching = game.World.Teaching;
        var current = snapshot.IsTeachingPaused ? snapshot.Freeze : null;
        var role = SeatLabels[(int)(game.Player?.Role ?? game.World.Party.PlayerRole)];
        var title = current?.Kind switch
        {
            TeachingFreezeKind.Mistake => "失误定格",
            TeachingFreezeKind.NewMechanic => "新机制暂停",
            not null => "暂停观察",
            _ => ResolveUmadStage(game) is { } stage
                ? $"P{stage}   {DrillName(UmadPracticeDirector.Active.GetSelectedSliceSpec(stage))}"
                : game.Zone?.Name ?? "副本练习"
        };
        if (Icon(FontAwesomeIcon.Bookmark, "副本教练")) coach();
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(TrimText(title, 9));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(title);
        var time = current?.Mistake?.ElapsedSeconds ?? game.Events.Elapsed;
        var meta = $"{role}    {FormatElapsed(time)}";
        Right(ImGui.CalcTextSize(meta).X + (current == null ? 0 : Unit * 1.85f + Gap));
        ImGui.TextColored(Subtle, meta);
        if (current != null)
        {
            ImGui.SameLine();
            if (Icon(FontAwesomeIcon.EllipsisH, "练习控制")) tools();
        }
        ImGui.Separator();
        if (current is { } stop)
        {
            DrawFreeze(game, teaching, stop, book, openGuide);
            return;
        }

        if (PracticeGlass.Action("暂停  F9", 4.9f * Unit, Unit * 1.65f))
            teaching.PauseManually(game);
        ImGui.SameLine();
        if (ImGui.Button("重来")) RestartCurrentWave(game, teaching);
        ImGui.SameLine();
        if (ImGui.Button($"{game.EventTimeScale:0.0}×"))
            game.EventTimeScale = game.EventTimeScale < .85f ? 1 : .6f;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("切换原速与 0.6 倍慢放");
        if (book)
        {
            ImGui.SameLine();
            if (Icon(FontAwesomeIcon.BookOpen, "本段攻略")) openGuide();
        }
        ImGui.SameLine();
        if (Icon(FontAwesomeIcon.EllipsisH, "更多控制")) ImGui.OpenPopup("live-actions");
        if (ImGui.BeginPopup("live-actions"))
        {
            if (ImGui.MenuItem("练习控制  ·  无敌 / 爆发药 / LB / 退出")) tools();
            if (ImGui.MenuItem("副本教练")) { activeCoachTab = 0; coach(); }
            if (ImGui.MenuItem($"失误复盘  ({snapshot.Mistakes.Count})")) { activeCoachTab = 1; coach(); }
            if (ImGui.MenuItem("点名设置")) { activeCoachTab = 2; coach(); }
            ImGui.Separator();
            if (ImGui.MenuItem("纯净实战", "", !IsAiDemoActive() && snapshot.Mode == TeachingMode.ReviewOnly))
                SetPureManualMode(game, teaching);
            if (ImGui.MenuItem("看点教学", "", !IsAiDemoActive() && snapshot.Mode == TeachingMode.WatchCue))
                SetWatchCueMode(game, teaching);
            if (ImGui.MenuItem("AI 示范", "", IsAiDemoActive())) SetAiDemoMode(game, teaching);
            ImGui.EndPopup();
        }
    }

    private static void DrawFreeze(Game game, MechanicTeaching teaching, TeachingFreeze stop,
        bool book, Action openGuide)
    {
        var mistake = stop.Mistake;
        var (title, count) = DescribeFailure(mistake?.Cause ?? stop.Headline);
        if (string.IsNullOrWhiteSpace(title)) title = stop.Title;
        if (ImGui.CalcTextSize(title).X * 1.3f < Available) Label(title, 1.3f);
        else DrawWrappedText(WhiteColor, title);
        if (count != null) ImGui.TextColored(CoralColor, count);
        if (mistake?.DistanceError is > 1.5f)
        {
            if (count != null) ImGui.SameLine();
            ImGui.TextColored(Subtle, $"偏离 {mistake.DistanceError.Value:F1} 米");
        }
        if (mistake?.PreventedByGodMode == true) ImGui.TextColored(AmberColor, "无敌已防止死亡");
        var action = count != null ? "提前进入分摊范围，等伤害结算后再离开。" : stop.Instruction;
        if (!string.IsNullOrWhiteSpace(action)) DrawWrappedText(WhiteColor, action);
        if (book)
        {
            if (ImGui.Button("本段攻略  ›")) openGuide();
            ImGui.SameLine();
        }
        if (ImGui.Button("AI 示范  ›"))
            RestartCurrentWave(game, teaching, lockSeed: true, switchToAiDemo: true);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("锁定本轮点名，以 0.6 倍速演示");
        ImGui.SameLine();
        if (ImGui.Button(showFreezeFullText ? "收起" : "详情")) showFreezeFullText = !showFreezeFullText;
        if (showFreezeFullText)
        {
            if (ImGui.BeginChild("##review-notes", new Vector2(-1, Unit * 9), false))
            {
                if (mistake != null) DrawWrappedText(Subtle, mistake.Cause);
                if (count != null) Section("当时提示", stop.Instruction);
                Section("机制原理", stop.Principle);
                Section("实战看点", stop.WatchFor);
                Section("处理口诀", stop.Rule);
                Section("换点名对照", stop.AlternateNote);
                DrawWrappedText(Subtle, "右键旋转视角，查看场地与队友位置。");
            }
            ImGui.EndChild();
            if (stop.Kind == TeachingFreezeKind.Mistake && ImGui.Button("关闭失误自动定格并继续"))
            {
                teaching.PauseOnMistake = false;
                teaching.ResumeFromFreeze(game);
            }
            if (stop.Kind == TeachingFreezeKind.NewMechanic && ImGui.Button("关闭新机制自动停并继续"))
            {
                teaching.StepPause = false;
                teaching.ResumeFromFreeze(game);
            }
        }
        ImGui.Separator();
        var half = (Available - Gap) * .5f;
        if (PracticeGlass.Action("重来这波", half)) RestartCurrentWave(game, teaching);
        ImGui.SameLine();
        if (ImGui.Button("继续   F9", new Vector2(half, 1.85f * Unit))) teaching.ResumeFromFreeze(game);
    }

    private static void Section(string title, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        ImGui.Spacing();
        ImGui.TextColored(Ice, title);
        DrawWrappedText(WhiteColor, text);
    }
}
