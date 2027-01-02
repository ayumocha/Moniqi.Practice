using AnoMech.Band;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;
using AnoMech.Windows;
using System.Text.Json;

namespace AnoMech.Tests;

[TestFixture]
public class IsshoniRoundTests
{
    [Test]
    public void EveryRoomEntrySurvivesTheRangePicker()
    {
        var choices = ProjectRoomDuty.ListedDuties.Where(d => d.Id.StartsWith("umad.")).ToList();
        Assert.That(choices, Has.Count.EqualTo(25));
        foreach (var d in choices)
        {
            var (p, type, index) = ClientBridgeWindow.RoomRange(d.Id);
            Assert.That(ClientBridgeWindow.RoomEntry(p, type, index), Is.EqualTo(d.Id));
            Assert.That(index, Is.LessThan(UmadPracticeDirector.GetSlicesForStage(p).Count));
        }
    }

    [Test]
    public void ReviewCannotBeMistakenForReadyOrCarriedAcrossRosterChanges()
    {
        var poll = new ReadyCheck();
        Guid player = Guid.NewGuid(), pull = Guid.NewGuid();
        poll.Refresh("setup 1");
        var vote = new PracticeReadyMessage(player, pull, poll.Revision, true, false);
        Assert.That(poll.Update(vote, pull, []), Is.False);
        Assert.That(poll.Update(vote, Guid.NewGuid(), [player]), Is.False);
        Assert.That(poll.Update(vote, pull, [player]), Is.True);
        Assert.That(poll.Update(vote, pull, [player]), Is.False);
        poll.Refresh("setup 1");
        Assert.That(poll.Ready, Does.Contain(player));
        Assert.That(poll.Update(vote with { Ready = false, Reviewing = true }, pull, [player]), Is.True);
        Assert.That(poll.Ready, Is.Empty);
        Assert.That(poll.Reviewing, Does.Contain(player));
        poll.Refresh("setup 2");
        Assert.That(poll.Reviewing, Is.Empty);
        Assert.That(poll.Update(vote, pull, [player]), Is.False);
    }

    [Test]
    public void ResolutionSeparatesTheEndpointFromTheNumberOfMistakes()
    {
        Assert.That(RoundResult.Resolve(false, true, 1, false, null, false), Is.EqualTo(RoundEnd.Drill));
        Assert.That(RoundResult.Resolve(false, true, 0, false, null, false), Is.EqualTo(RoundEnd.Phase));
        Assert.That(RoundResult.Resolve(true, false, 0, false, null, false), Is.EqualTo(RoundEnd.Victory));
        Assert.That(RoundResult.Resolve(false, false, 0, true, null, false), Is.EqualTo(RoundEnd.Wipe));
        Assert.That(RoundResult.Resolve(false, false, 0, false, "狂暴", false), Is.EqualTo(RoundEnd.Enrage));
        Assert.That(RoundResult.Resolve(false, false, 0, false, "解谜未完成", false), Is.EqualTo(RoundEnd.Gate));
        Assert.That(RoundResult.Resolve(false, false, 0, false, null, true), Is.EqualTo(RoundEnd.Interrupted));
        Assert.That(RoundResult.Resolve(false, false, 0, false, null, false), Is.EqualTo(RoundEnd.Stopped));
    }

    [Test]
    public void OnlyConfirmedCompleteResultsAreClean()
    {
        var result = new RoundResult(Guid.NewGuid(), RoundEnd.Drill, 1, 1, 1, 21.5f, 0, true, "");
        var history = new PullReview(DateTime.Now, "", [], []) { MySeat = 3, Result = result };
        Assert.That(history.Clean, Is.True);
        Assert.That((history with { Result = result with { Count = 1 } }).Clean, Is.False);
        Assert.That((history with { Result = result with { End = RoundEnd.Stopped } }).Clean, Is.False);
        Assert.That((history with { Result = null }).Clean, Is.False);
        Assert.That((result with { Duration = float.NaN }).Valid || (result with { Slice = 99 }).Valid, Is.False);
        Assert.That(result.PracticeReduction, Is.Null);
        Assert.That((result with { PracticeReduction = -1 }).Valid, Is.False);
        Assert.That((result with { PracticeReduction = 61 }).Valid, Is.False);
        Assert.That(result.AiTankReduction, Is.Null);
        Assert.That((result with { AiTankReduction = -1 }).Valid, Is.False);
        Assert.That((result with { AiTankReduction = 61 }).Valid, Is.False);
        result = result with { PracticeReduction = 17, AiTankReduction = 20 };
        var json = JsonSerializer.Serialize<MpMessage>(new BandResultMessage(result));
        Assert.That(JsonSerializer.Deserialize<MpMessage>(json), Is.EqualTo(new BandResultMessage(result)));
        var legacy = JsonSerializer.Deserialize<PullReview>("""{"Deaths":[],"Timing":[],"Plan":"old"}""")!;
        Assert.That(legacy.MySeat, Is.EqualTo(-1));
        Assert.That(legacy.Clean, Is.False);
    }

    [Test]
    public void MatchingExplainsSeatJobTimeAndMutedOutput()
    {
        var plan = new Plan("Sage", [new(1, 23, 3, 40, 24298)], []);
        string Summarize(int role, int job, float from = 0, bool muted = false) =>
            Plan.MatchSummary(plan, 1, role, job, true, true, muted, false, 3, from, 40);
        Assert.That(Summarize(3, 40), Does.Contain("1 条安排"));
        Assert.That(Summarize(2, 40), Does.Contain("没有分配"));
        Assert.That(Summarize(3, 28), Does.Contain("职业不符"));
        Assert.That(Summarize(3, 40, 24), Does.Contain("本段无安排"));
        Assert.That(Summarize(3, 40, muted: true), Does.Contain("均已关闭"));
    }

    [Test, NonParallelizable]
    public void SoloDrillStopsTheDisplayClockAndPersistsOneSummaryEvenWithoutAPlan()
    {
        using var scope = new TestClient.RoomScope();
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = 40;
        fake.BattleCharas.Player.Level = 100;
        using var game = new Game();
        using var room = new MultiplayerManager();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        DalamudServices.Install(nameof(Plugin.Multiplayer), room);
        var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
        using var band = new BandSession(game, path);
        void Frame() { fake.Frame(.04f, game.Tick); band.Tick(); }
        game.ZoneIn(UmadZone.Instance, SessionMode.Local);
        Frame();
        game.GodMode = true;
        var party = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(new UmadRun(1,1,true), party, 0, UmadControlDuty.Waymark, 301));
        for (int i = 0; i < 1300 && !band.HasResult; i++) Frame();
        Assert.That(band.Result?.Result?.End, Is.EqualTo(RoundEnd.Drill));
        var seconds = band.Seconds;
        Assert.That(seconds, Is.InRange(5f, 45f));
        for (int i = 0; i < 80; i++) Frame();
        Assert.That(band.Seconds, Is.EqualTo(seconds));
        game.Leave();
        Frame();
        Assert.That(band.Reviews, Has.Count.EqualTo(1));
        Assert.That(File.Exists(Path.Combine(path, "history.json")), Is.True);
    }
}
