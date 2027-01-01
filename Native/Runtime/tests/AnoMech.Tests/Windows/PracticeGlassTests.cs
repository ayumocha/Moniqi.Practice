using System.Reflection;
using System.Runtime.CompilerServices;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;
using AnoMech.Windows;
using Dalamud.Plugin.Services;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Moniqi.Control.Protocol;
using Coach = AnoMech.Windows.MechanicTeachingOverlay;

namespace AnoMech.Tests;

public sealed class PracticeGlassTests
{
    [TestCase(1, 3, false, false, "P1   准备中   H2")]
    [TestCase(3, 0, true, true, "P3   已准备   MT")]
    [TestCase(5, 1, true, false, "P5   未准备   ST")]
    [TestCase(2, -1, true, false, "P2   未准备   待选位")]
    public void FoldedPreparationKeepsTheSelectedSeatAndReadyState(int stage, int seat, bool room, bool ready, string expected)
        => Assert.That(ClientBridgeWindow.PreparationLabel(stage, seat, room, ready), Is.EqualTo(expected));

    [TestCase(2, 16f, 9f)]
    [TestCase(4, 24f, 14f)]
    public void HeaderReservesSquareTargetsAndOnlyTheGapsBetweenThem(int count, float em, float gap)
    {
        var side = PracticeGlass.IconSide * em;
        Assert.That(PracticeGlass.TitleToolsWidth(count, em, gap), Is.EqualTo(count * side + (count - 1) * gap).Within(.01f));
        Assert.That(side, Is.GreaterThan(1.5f * em));
    }

    [Test]
    public void AppearanceResetKeepsPracticeChoices()
    {
        var ui = new PracticeAppearance
        {
            Scale = 500, TextSize = -4, Transparency = 200, Shadow = false, Blur = false,
            ReducedMotion = true, LastDuty = "umad", LastStage = 3, LastSlice = 2,
            LastSeat = 3, LastMode = 2, LastFreeze = false, CompactLobby = true
        };
        Assert.That(ui.Zoom, Is.EqualTo(1.5f).Within(.001));
        Assert.That(ui.FontScale, Is.EqualTo(1.25f).Within(.001));
        Assert.That(ui.Opacity, Is.EqualTo(.15f).Within(.001));
        ui.ResetAppearance();
        Assert.That(ui.FontScale, Is.EqualTo(1f));
        Assert.That(ui.Opacity, Is.EqualTo(.30f).Within(.001));
        Assert.That(ui.Shadow && ui.Blur && !ui.ReducedMotion, Is.True);
        Assert.That((ui.LastDuty, ui.LastStage, ui.LastSlice, ui.LastSeat, ui.LastMode, ui.LastFreeze, ui.CompactLobby),
            Is.EqualTo(("umad", 3, 2, 3, 2, false, true)));
    }

    [Test]
    public void CompactWindowsLeaveMoreOfTheArenaVisibleAndAllPagesFitSmallViewports()
    {
        float Width(bool live, bool small) => ClientBridgeWindow.WindowWidth(GlassPage.Home, live, small, 18, 1920);
        Assert.That(Width(true, false), Is.LessThan(Width(false, true)));
        Assert.That(Width(false, true), Is.LessThan(Width(false, false)));
        foreach (var page in Enum.GetValues<GlassPage>())
            Assert.That(ClientBridgeWindow.WindowWidth(page, false, false, 36, 640), Is.InRange(1, 632));
    }

    [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
    public void EveryGuideChapterTargetsAPlayableSliceAndEverySliceHasAChapter(int stage)
    {
        var chapters = UmadTeaching.OverviewForStage(stage).Chapters!;
        var slices = UmadPracticeDirector.GetSlicesForStage(stage);
        Assert.That(Coach.SliceForChapter(stage, -1), Is.EqualTo(-1));
        Assert.That(Coach.SliceForChapter(stage, chapters.Count), Is.EqualTo(-1));
        for (var i = 0; i < chapters.Count; i++)
            Assert.That(Coach.SliceForChapter(stage, i), Is.InRange(0, slices.Count - 1), chapters[i].Title);
        foreach (var spec in slices)
        {
            var chapter = Coach.ChapterForSlice(stage, spec.SliceIndex);
            Assert.That(Coach.SliceForChapter(stage, chapter), Is.EqualTo(spec.SliceIndex), spec.FullTitle);
            Assert.That(Coach.DrillName(spec), Is.Not.Empty);
        }
    }

    [TestCase("呼啦啦爆炎 (2/4 players in stack)", "分摊人数不足", "2 / 4 人")]
    [TestCase("4/4 players in stack", "4/4 players in stack", null)]
    [TestCase("8/4 players in stack", "8/4 players in stack", null)]
    [TestCase("传染失败", "传染失败", null)]
    [TestCase("?/4 players in stack", "?/4 players in stack", null)]
    public void ReviewOnlyCondensesRecognizedUnderfilledStacks(string reason, string headline, string? count)
        => Assert.That(Coach.DescribeFailure(reason), Is.EqualTo((headline, count)));

    [TestCase(0), TestCase(1), TestCase(3), TestCase(5)]
    public void OnlyExplicitDutyPreviewsCarryAPhase(int stage)
    {
        using var scope = new TestClient.RoomScope();
        var fake = FakeGame.Install();
        using var game = new Game { ManualPulls = true };
        using var room = new MultiplayerManager();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        DalamudServices.Install(nameof(Plugin.Multiplayer), room);
        DalamudServices.Install(nameof(Plugin.ObjectTable), DispatchProxy.Create<IObjectTable, DalamudServices.NullService>());
        var duty = new UmadControlDuty(game);
        var registry = new DutyRegistry();
        registry.Register(duty);
        var controls = new GameRuntimeControlAdapter(game, registry);
        var phase = stage == 0 ? "" : PracticeEntry.Umad[stage - 1].Id;
        var entry = ClientBridgeWindow.EnterDuty("umad");
        Assert.That(entry.phaseId, Is.Empty);
        Assert.That(entry.dutyId, Is.EqualTo("umad"));
        Assert.That(entry.action, Is.EqualTo("enter"));
        Assert.That(ClientBridgeWindow.CanChooseDrill(game, false), Is.False);
        if (stage > 0) entry.phaseId = phase; // Explicit desktop preview.
        var ready = false;
        controls.BeginFromPanel(entry,
            result => { Assert.That(result.Succeeded, Is.True, result.Message); ready = true; });
        for (var i = 0; i < 10; i++) fake.Frame(.05f, delta => { game.Tick(delta); controls.Tick(); });
        Assert.That(ready, Is.True);
        Assert.That(controls.EntryPreview("umad"), Is.EqualTo(phase));
        Assert.That(ClientBridgeWindow.CanChooseDrill(game, false), Is.True);
        Assert.That(ClientBridgeWindow.CanChooseDrill(game, true), Is.False);
        var preview = PracticeEntry.Selected(PracticeEntry.Umad, controls.EntryPreview("umad"));
        Assert.That(ClientBridgeWindow.EntryToConfirm(game, preview)?.Id ?? "", Is.EqualTo(phase));
        Assert.That(game.CanPull, Is.False);
        Assert.That(game.ActiveScenario, Is.Null);
        Assert.That(game.Opening, Is.Null);
        game.Leave();
        fake.Frame(.05f, delta => { game.Tick(delta); controls.Tick(); });
        Assert.That(controls.EntryPreview("umad"), Is.Empty);
    }

    public class EquippedSage : DalamudServices.NullService
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method?.Name switch
        {
            "get_LocalPlayer" => DispatchProxy.Create<IPlayerCharacter, EquippedSage>(),
            "get_ClassJob" => new Lumina.Excel.RowRef<Lumina.Excel.Sheets.ClassJob>(null!, 40, null),
            "get_Level" => (byte)100,
            _ => base.Invoke(method, args)
        };
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DutyPreparationHonorsTheExplicitCountdownChoice(bool countdown)
    {
        using var scope = new TestClient.RoomScope();
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.Level = 100;
        fake.BattleCharas.Player.ClassJob = 40;
        using var game = new Game { ManualPulls = true };
        using var room = new MultiplayerManager();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration { PracticeCountdownSeconds = 15 });
        DalamudServices.Install(nameof(Plugin.Game), game);
        DalamudServices.Install(nameof(Plugin.Multiplayer), room);
        DalamudServices.Install(nameof(Plugin.ObjectTable), DispatchProxy.Create<IObjectTable, EquippedSage>());
        var registry = new DutyRegistry();
        registry.Register(new UmadControlDuty(game));
        var controls = new GameRuntimeControlAdapter(game, registry);
        var plugin = (Plugin)RuntimeHelpers.GetUninitializedObject(typeof(Plugin));
        typeof(Plugin).GetProperty(nameof(Plugin.Controls), BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(plugin, controls);
        using var window = new ClientBridgeWindow(() => null, plugin);
        void Frames(int count)
        {
            for (var i = 0; i < count; i++)
                fake.Frame(.05f, delta => { window.Tick(); game.Tick(delta); controls.Tick(); });
        }
        var director = UmadPracticeDirector.Active;
        var original = director.GetSelectedSlice(3);
        var first = director.GetSelectedSlice(1);
        var previousAi = AnoMech.Core.SimObjects.DebugBotControl.Enabled;
        try
        {
            var choice = new ClientBridgeWindow.PracticeChoice(3, 2, 3, 2, true);
            window.QueuePractice(choice, true);
            Frames(2);
            Assert.That(game.Zone, Is.Null);
            controls.BeginFromPanel(ClientBridgeWindow.EnterDuty("umad"),
                result => Assert.That(result.Succeeded, Is.True, result.Message));
            Frames(10);
            Assert.That(game.Opening, Is.Null);
            Assert.That(controls.EntryPreview("umad"), Is.Empty);
            Assert.That(director.GetSelectedSlice(3), Is.EqualTo(original));
            Assert.That(AnoMech.Band.ActLink.Roster(game), Is.Null);
            window.QueueArena(3);
            Frames(30);
            Assert.That(game.Opening?.Parameters.Scenario, Is.TypeOf<UmadRun>());
            Assert.That(game.ActiveScenario, Is.Null);
            Assert.That(game.CanPull, Is.True);
            Assert.That(game.CountingDown, Is.False);
            Assert.That(controls.SelectedPhase, Is.EqualTo(PracticeEntry.Umad[2].Id));
            Assert.That(director.GetSelectedSlice(3), Is.Zero);
            var party = AnoMech.Band.ActLink.Roster(game);
            Assert.That(party, Has.Length.EqualTo(8));
            Assert.That(party![(int)game.World.Party.PlayerRole], Is.EqualTo(game.Player!.EntityId));
            window.QueuePractice(choice, countdown);
            Frames(30);
            Assert.That(controls.SelectedPhase, Is.EqualTo(PracticeEntry.Umad[2].Id));
            Assert.That(NpcControlService.For(game).PlayerRoleOverride, Is.EqualTo(3));
            Assert.That(game.World.Teaching.Enabled, Is.True);
            Assert.That(game.World.Teaching.Mode, Is.EqualTo(TeachingMode.WatchCue));
            Assert.That(game.World.Teaching.PauseOnMistake, Is.True);
            Assert.That(director.GetSelectedSlice(3), Is.EqualTo(2));
            Assert.That(game.CountingDown, Is.EqualTo(countdown));
            Assert.That(ClientBridgeWindow.CanChooseDrill(game, false), Is.EqualTo(!countdown));
            // Dancing Mad owns its countdown inside the scenario.
            if (countdown)
            {
                Assert.That(game.ActiveScenario, Is.TypeOf<UmadRun>());
                Assert.That(PullCountdown.Remaining(game), Is.InRange(12f, 15f));
            }
            else
            {
                Assert.That(game.ActiveScenario, Is.Null);
                Assert.That(game.CanPull, Is.True);
                window.QueuePractice(choice with { Stage = 1, Slice = 1, Freeze = false }, false);
                Frames(30);
                Assert.That(controls.SelectedPhase, Is.EqualTo(PracticeEntry.Umad[0].Id));
                Assert.That(game.World.Teaching.PauseOnMistake, Is.False);
                Assert.That(game.CountingDown, Is.False);
            }
            game.Leave();
            Frames(3);
            Assert.That(ClientBridgeWindow.CanChooseDrill(game, false), Is.False);
        }
        finally
        {
            director.SetSelectedSlice(3, original);
            director.SetSelectedSlice(1, first);
            AnoMech.Core.SimObjects.DebugBotControl.Enabled = previousAi;
        }
    }
}
