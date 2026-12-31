using System.Reflection;
using System.Text.Json;
using AnoMech.Control;
using AnoMech.Core.Combat;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadExitTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void LeaveAfterDrillRestoresInnAndHealthEvenIfModelCloseFails(bool fault)
    {
        var fake = FakeGame.Install();
        var player = fake.BattleCharas.Player;
        player.Level = 100;
        player.ClassJob = 40;
        const uint original = 185793;
        player.Health = player.MaxHealth = original;
        using var game = new Game();
        var log = TraceLog.Create(() => game.Events.Elapsed);
        DalamudServices.Install(nameof(Plugin.Log), log);
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        var director = UmadPracticeDirector.Active;
        var previousLoop = director.AutoLoopDrill;
        var previousSlice = director.P1DrillSlice;
        var previousAi = DebugBotControl.Enabled;
        try
        {
            DebugBotControl.Enabled = true;
            director.P1DrillSlice = UmadP1DrillSlice.Gi1Wave1;
            director.AutoLoopDrill = false;
            void Frame() => fake.Frame(1f / 30, game.Tick);
            game.ZoneIn(UmadZone.Instance, SessionMode.Local);
            Frame();
            game.World.Teaching.Enabled = true;
            var run = new UmadRun(1);
            var roster = NpcControlService.For(game).CreateEncounterParty();
            game.StartScenario(new RunScenarioParams(run, roster, 0, UmadControlDuty.Waymark, 301));
            game.GodMode = true;
            for (var i = 0; i < 640 && !run.DrillCompleted; i++) Frame();
            Assert.That(run.DrillCompleted, Is.True);
            Assert.That(player.MaxHealth, Is.Not.EqualTo(original));
            var combat = game.PartyCombat!;
            var models = game.World.Party.ActiveMembers().Select(m => combat.Model(m)).OfType<CombatJobModelBridge>().ToArray();
            Assert.That(models.Length, Is.GreaterThan(1));
            Assert.That(models.All(m => CombatBossModBlm90.Snapshot(m) == null), Is.True);
            var closeAttempts = 0;
            if (fault)
            {
                // Fail one model's real dispose request while all other seats still need cleanup.
                var dispatch = typeof(CombatJobModelBridge).GetField("dispatch", BindingFlags.NonPublic | BindingFlags.Instance)!;
                var send = (Func<object, JsonElement>)dispatch.GetValue(models[0])!;
                dispatch.SetValue(models[0], (Func<object, JsonElement>)(request =>
                {
                    if (request.GetType().GetProperty("op")?.GetValue(request) is not "dispose") return send(request);
                    closeAttempts++;
                    throw new NullReferenceException("Injected failure closing one seat");
                }));
            }
            var exits = 0;
            game.InstanceExited += () => exits++;
            game.Leave();
            Frame();
            Assert.That(closeAttempts, Is.EqualTo(fault ? 1 : 0));
            Assert.That(exits, Is.EqualTo(1));
            Assert.That(game.ActiveScenario, Is.Null);
            Assert.That(game.PartyCombat, Is.Null);
            Assert.That(game.Zone, Is.Null);
            Assert.That(fake.Zone.IsInInn(), Is.True);
            Assert.That(player.MaxHealth, Is.EqualTo(original));
            Assert.That(game.CaptureLastRun()?.outcome, Is.EqualTo("drill"));
            var retired = typeof(CombatJobModelBridge).GetField("disposed", BindingFlags.NonPublic | BindingFlags.Instance)!;
            Assert.That(models.All(m => retired.GetValue(m) is true), Is.True);
            game.Leave();
            Frame();
            Assert.That(exits, Is.EqualTo(1));
        }
        finally
        {
            director.P1DrillSlice = previousSlice;
            director.AutoLoopDrill = previousLoop;
            DebugBotControl.Enabled = previousAi;
        }
    }
}
