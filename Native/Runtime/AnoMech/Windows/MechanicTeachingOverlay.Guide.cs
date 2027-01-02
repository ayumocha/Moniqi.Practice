using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Full;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

internal static partial class MechanicTeachingOverlay
{
    // Multiple chapters can share one playable segment. Zero denotes a full phase.
    private static readonly int[][] ChapterSlices =
    [
        [0, 0, 1, 2, 3, 3, 4, 4],
        [0, 1, 1, 2, 2],
        [0, 1, 2, 3, 3, 3],
        [0, 1, 2, 2, 2, 2],
        [0, 1, 1, 2, 3, 4]
    ];
    private static readonly Lazy<TeachingOverview>[] Guides =
    [
        new(() => UmadTeaching.OverviewForStage(1)), new(() => UmadTeaching.OverviewForStage(2)),
        new(() => UmadTeaching.OverviewForStage(3)), new(() => UmadTeaching.OverviewForStage(4)),
        new(() => UmadTeaching.OverviewForStage(5))
    ];
    private static bool spreadExample, southWestExample;

    internal static int SliceForChapter(int stage, int chapter)
    {
        if (stage < 1 || stage > ChapterSlices.Length) return -1;
        var slices = ChapterSlices[stage - 1];
        return chapter >= 0 && chapter < slices.Length ? slices[chapter] : -1;
    }

    internal static int ChapterForSlice(int stage, int slice) =>
        stage < 1 || stage > ChapterSlices.Length ? 0 : Math.Max(0, Array.IndexOf(ChapterSlices[stage - 1], slice));

    internal static void OpenChapter(int stage, int? preview)
    {
        selectedGuideChapter = stage == 0 ? 0 :
            ChapterForSlice(stage, preview ?? UmadPracticeDirector.Active.GetSelectedSlice(stage));
        spreadExample = southWestExample = false;
    }

    internal static void PracticeChapter(Game game, int stage, int slice)
    {
        if (game.Mode != SessionMode.Local || game.Zone != UmadZone.Instance ||
            ResolveUmadStage(game) != stage || game.Opening?.Requested == true) return;
        LaunchStageSlice(game, game.World.Teaching, stage, slice, startImmediately: true);
    }

    internal static int DrawBook(int stage, TeachingOverview? fallback, bool frozen, bool canStart)
    {
        var overview = stage is >= 1 and <= 5 ? Guides[stage - 1].Value : fallback;
        if (overview?.Chapters is not { Count: > 0 } chapters) return -2;
        selectedGuideChapter = Math.Clamp(selectedGuideChapter, 0, chapters.Count - 1);
        var em = Unit;
        var game = Plugin.Game;
        ImGui.TextWrapped(overview.PhaseTitle);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(overview.StrategyTag);
        ImGui.Separator();
        float height = MathF.Max(6 * em, ImGui.GetContentRegionAvail().Y - 1.85f * em - ImGui.GetStyle().ItemSpacing.Y * 2 - 2);
        float sidebar = Available * .29f;
        if (ImGui.BeginChild("##guide-index", new Vector2(sidebar, height), false))
        {
            Label("机制目录", 1, Subtle);
            ImGui.Spacing();
            for (var i = 0; i < chapters.Count; i++)
            {
                var shortTitle = stage == 1 && i == 2 ? "连线冰火" : chapters[i].Title;
                if (Row("chapter" + i, shortTitle, i == selectedGuideChapter, chapters[i].Title))
                    selectedGuideChapter = i;
            }
        }
        ImGui.EndChild();
        ImGui.SameLine();
        var chapter = chapters[selectedGuideChapter];
        if (ImGui.BeginChild($"##reader-{stage}-{selectedGuideChapter}", new Vector2(-1, height), false))
        {
            var example = stage == 1 && selectedGuideChapter == 2;
            if (example) DrawExample();
            else DrawWrappedText(WhiteColor, chapter.Title);
            Section("机制原理", chapter.Principle);
            Section("实战看点", chapter.WatchFor);
            Section(stage == 0 ? "处理方法" : "鸟野一套", chapter.BirdPfSolution);
            Section("打法", overview.StrategyTag);
        }
        ImGui.EndChild();
        ImGui.Separator();
        if (ImGui.Button(frozen ? "返回复盘" : "返回")) return -2;
        ImGui.SameLine();
        ImGui.BeginDisabled(selectedGuideChapter == 0);
        if (ImGui.Button("上一节")) selectedGuideChapter--;
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.TextColored(Subtle, $"{selectedGuideChapter + 1} / {chapters.Count}");
        ImGui.SameLine();
        ImGui.BeginDisabled(selectedGuideChapter + 1 == chapters.Count);
        if (ImGui.Button("下一节")) selectedGuideChapter++;
        ImGui.EndDisabled();
        var slice = SliceForChapter(stage, selectedGuideChapter);
        if (slice < 0) return -1;
        var sameStart = (game.ActiveScenario ?? game.Opening?.Parameters.Scenario) is not UmadRun run ||
            run.StartingStage == stage;
        var choosing = ClientBridgeWindow.CanChooseDrill(game, Plugin.Multiplayer.InSession);
        if (!choosing && (!game.World.Teaching.Enabled || !sameStart || ResolveUmadStage(game) != stage))
            canStart = false;
        Right(7.5f * em);
        ImGui.BeginDisabled(!canStart);
        var start = PracticeGlass.Action(choosing ? "选用本段" : slice == 0 ? "练习整段" : "练习本段", 7.5f * em);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(canStart ? UmadPracticeDirector.GetSliceSpec(stage, slice).FullTitle :
                "仅单人准备时可选段。联机由房主在场内调整，战斗中仅供查阅。");
        if (!start || !canStart) return -1;
        return slice;
    }

    private static void DrawExample()
    {
        Label("连线冰火", 1.28f);
        ImGui.SameLine();
        ImGui.TextColored(Subtle, "H2 · 示例");
        if (ImGui.RadioButton("左上安全", !southWestExample)) southWestExample = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("左下安全", southWestExample)) southWestExample = true;
        if (ImGui.RadioButton("分摊", !spreadExample)) spreadExample = false;
        ImGui.SameLine();
        if (ImGui.RadioButton("分散", spreadExample)) spreadExample = true;
        var em = Unit;
        var width = Available;
        float radius = MathF.Min(5 * em, width * .24f);
        var origin = ImGui.GetCursorScreenPos();
        var center = origin + new Vector2(radius + 2, radius + em * 1.3f);
        var draw = ImGui.GetWindowDrawList();
        draw.AddText(center - new Vector2(em * .3f, radius + em * 1.2f), 0xFFFFFFFF, "N");
        for (var sector = 0; sector < 2; sector++)
        {
            var start = MathF.PI * (sector + (southWestExample ? .5f : 0f));
            draw.PathLineTo(center);
            draw.PathArcTo(center, radius, start, start + MathF.PI / 2, 24);
            draw.PathFillConvex(0x554BCB91);
        }
        draw.AddCircle(center, radius, 0xCCFFFFFF, 72, 1.4f);
        var x = Vector2.UnitX * radius;
        var y = Vector2.UnitY * radius;
        draw.AddLine(center - x, center + x, 0x99FFFFFF);
        draw.AddLine(center - y, center + y, 0x99FFFFFF);
        var sign = southWestExample ? 1f : -1f;
        var spot = spreadExample
            ? (southWestExample ? new Vector2(-3f, 15f) : new Vector2(-14f, -1f))
            : new Vector2(-5.2f, sign * 2.5f);
        var pos = center + spot * (radius / 20f);
        var startPos = center + UmadP1FullAi.BeforePush(spot) * (radius / 20f);
        draw.AddLine(startPos, pos, 0xB0FFFFFF, 1.5f);
        draw.AddCircleFilled(startPos, em * .28f, 0xFFFFFFFF);
        draw.AddCircle(pos, em * .88f, ImGui.GetColorU32(Mint), 32, 2);
        draw.AddText(pos - ImGui.CalcTextSize("H2") / 2, 0xFFFFFFFF, "H2");
        draw.AddText(center + new Vector2(.42f, -.40f * sign) * radius - ImGui.CalcTextSize("DPS") / 2, 0xFFFFFFFF, "DPS");
        ImGui.Dummy(new Vector2(2 * radius + 5, radius * 2 + em * 1.5f));
        if (width > 23 * em) ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.PushTextWrapPos(0);
        ImGui.TextUnformatted("01   认元素环，再看真假");
        ImGui.Spacing();
        ImGui.TextUnformatted("02   有线从白点起步，落地后补位");
        ImGui.Spacing();
        ImGui.TextUnformatted(spreadExample ? (southWestExample ? "03   H2 靠 C 外侧分散" : "03   H2 靠 D 外侧分散") : "03   与双坦和 H1 分摊");
        ImGui.PopTextWrapPos();
        ImGui.EndGroup();
        ImGui.TextColored(Subtle, "H2 圈为最终站位，无线直接就位");
    }
}
