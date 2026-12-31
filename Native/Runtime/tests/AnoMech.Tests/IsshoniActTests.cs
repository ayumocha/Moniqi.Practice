using System.IO.Pipes;
using System.Reflection;
using System.Text.Json;
using AnoMech.Band;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;
using Moniqi.Control.Protocol;

namespace AnoMech.Tests;

[TestFixture]
public sealed class IsshoniActTests
{
    private const string Stamp = "2026-12-31T11:22:33.456+08:00";
    private static string Input(string type, string body) => $"{type}|{Stamp}|{body}|";
    private static string? Map(string type, string body, int mask = 15) =>
        new ActLogMapper().Convert(Input(type, body), 1363, mask, id => id == 0x10000001 ? "贤者" : null);

    [Test]
    public void ManualAtEntryAndAgainAfterExitEvenWithOldPreferences()
    {
        using var scope = new TestClient.RoomScope();
        var fake = FakeGame.Install();
        using var game = new Game();
        using var room = new MultiplayerManager();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration { BotControlsPlayer = true });
        DalamudServices.Install(nameof(Plugin.Game), game);
        DalamudServices.Install(nameof(Plugin.Multiplayer), room);
        var registry = new DutyRegistry();
        registry.Register(new UmadControlDuty(game));
        var adapter = new GameRuntimeControlAdapter(game, registry);
        Assert.That(adapter.PlayerAiRequested || adapter.LocalAi || room.DebugBotControlled || game.GodMode, Is.False);
        var prior = DebugBotControl.Enabled;
        try
        {
            game.ZoneIn(UmadZone.Instance, SessionMode.Local);
            fake.Frame(.04f, game.Tick);
            Assert.That(game.ZoneReady, Is.True);
            adapter.BeginFromPanel(new() { action = "setInvincible", enabled = true }, r => Assert.That(r.Succeeded, Is.True));
            adapter.BeginFromPanel(new() { action = "setSpeed", speed = .75f }, r => Assert.That(r.Succeeded, Is.True));
            Assert.That((game.GodMode, game.EventTimeScale), Is.EqualTo((true, .75f)));
            typeof(GameRuntimeControlAdapter).GetProperty(nameof(adapter.PlayerAiRequested),
                BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(adapter, true);
            DebugBotControl.Enabled = true;
            game.Leave();
            fake.Frame(.04f, game.Tick);
            Assert.That(game.Zone, Is.Null);
            Assert.That((adapter.PlayerAiRequested, DebugBotControl.Enabled, game.GodMode, game.EventTimeScale),
                Is.EqualTo((false, false, false, 1f)));
        }
        finally { DebugBotControl.Enabled = prior; }
    }

    [Test]
    public void OnlyCompleteDistinctDancingMadRostersReachThePartyParser()
    {
        var batch = new ActBatch { client = Guid.NewGuid().ToString("N"), seq = 1, created = 100, zone = 1363,
            roster = [0x10FFFE01, 0x10FFFE02, 0x10FFFE03, 0x12345678, 0x10FFFE04, 0x10FFFE05, 0x10FFFE06, 0x10FFFE07] };
        Assert.That(batch.Valid(100), Is.True);
        Assert.That(batch.PartyLine().Split('|')[2..], Is.EqualTo(new[] { "8", "10FFFE01", "10FFFE02",
            "10FFFE03", "12345678", "10FFFE04", "10FFFE05", "10FFFE06", "10FFFE07", "0000000000000000" }));
        batch.zone = 968;
        Assert.That(batch.Valid(100), Is.False);
        batch.zone = 1363;
        foreach (var id in new uint[] { 0, 0xE0000000, 0x10FFFE01 })
        {
            batch.roster[3] = id;
            Assert.That(batch.Valid(100), Is.False);
            Assert.That(batch.PartyLine(), Is.Null);
        }
        batch.roster = [1, 2];
        Assert.That(batch.Valid(100), Is.False);
        batch.roster = [];
        Assert.That(batch.PartyLine(), Does.EndWith("|0|0000000000000000"));
        batch.roster = null;
        Assert.That(batch.Valid(100), Is.True);
        Assert.That(batch.PartyLine(), Is.Null);
    }

    [Test]
    public void H2FalseIceUsesActualStackAndKeepsReviewMarkers()
    {
        var state = new AnoMech.Scenarios.Umad.P1GravenImage1.UmadP1GravenImage1State(new AnoMech.Scenarios.Rng(8),
            new() { Ice1DiagonalB = false, Fire1IsStack = true, Ice1IsLie = true });
        var target = AnoMech.Scenarios.Umad.P1Full.UmadP1FullAi.Gi1Magic1RoleSpot(state, AnoMech.Core.Game.Party.PartyRole.ShieldHealer);
        Assert.That((target.X, target.Y), Is.EqualTo((-5.2f, -2.5f)));
        var reason = UmadRun.ExplainPenalty(UmadConstants.StatusId.DamageDown, UmadConstants.ActionId.BlizzardIIIBlowout_FakeAnim);
        Assert.That(reason, Does.Contain("假冰").And.Contain("应站进"));
        var hit = new Incident(1, 19.3f, 3, -4.2f, 2.2f, reason) { ReferenceX = target.X, ReferenceZ = target.Y };
        Assert.That(Incident.Direction(hit.X, hit.Z), Is.EqualTo("西南"));
        Assert.That(Incident.Direction(target.X, target.Y), Is.EqualTo("西北"));
        Assert.That(JsonSerializer.Deserialize<Incident>(JsonSerializer.Serialize(hit)), Is.EqualTo(hit));
        Assert.That((hit with { ReferenceX = float.NaN }).Valid, Is.False);
        Assert.That((hit with { ReferenceX = null }).Valid, Is.False);
        Assert.That(new Incident(1, 1, 3, 0, 0, "获得伤害降低").Valid, Is.True);
    }

    [Test]
    public void PenaltyWithoutTeachingUsesSnapshotAndCountsAgainstCleanRun()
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
        using var band = new BandSession(game, Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N")));
        void Frame() => fake.Frame(.04f, game.Tick);
        game.ZoneIn(UmadZone.Instance, SessionMode.Local);
        Frame();
        var roster = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(new UmadRun(1), roster, 0, UmadControlDuty.Waymark, 301));
        Frame();
        game.World.Teaching.Enabled = false;
        var actor = game.World.Party.Get((int)game.World.Party.PlayerRole)!;
        actor.SetPosition(new System.Numerics.Vector3(-4.2f, 0, 2.2f));
        game.World.SimEvents.Raise(new StatusAdded(actor, UmadConstants.StatusId.DamageDown, 1, 0,
            UmadActions.BlizzardBlowoutRealLie, null));
        actor.SetPosition(System.Numerics.Vector3.Zero);
        game.World.SimEvents.Dispatch();
        Assert.That(game.World.Teaching.Mistakes.Single().Cause, Does.Contain("假冰"));
        Assert.That(game.Paused, Is.False);
        game.Leave();
        Frame();
        var entry = band.Reviews.Single().Deaths.Single();
        Assert.That(entry.X, Is.EqualTo(-4.2f).Within(.00001f));
        Assert.That(entry.Z, Is.EqualTo(2.2f).Within(.00001f));
        Assert.That(entry.Reason, Does.Contain("扩大大冰封"));
    }

    [Test]
    public void ProtectionRecordsFailureWithoutKillingOrPausingTheSeat()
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
        using var band = new BandSession(game, Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N")));
        void Frame() => fake.Frame(.04f, game.Tick);
        game.ZoneIn(UmadZone.Instance, SessionMode.Local);
        Frame();
        var roster = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(new UmadRun(1), roster, 0, UmadControlDuty.Waymark, 301));
        Frame();
        game.GodMode = true;
        var player = game.Player!;
        var position = player.Position;
        Assert.That(game.Kill(player, "test lethal"), Is.False);
        Assert.That(player.Dead || game.Paused, Is.False);
        Assert.That(game.LastRun!.Issues.Count(i => i.Description.Contains("test lethal")), Is.EqualTo(1));
        game.Leave();
        Frame();
        var incident = band.Reviews.Single().Deaths.Single(i => i.Reason.Contains("test lethal"));
        Assert.That((incident.Phase, incident.Seat, incident.X, incident.Z), Is.EqualTo((1, (int)player.Role, position.X, position.Z)));
        Assert.That(incident.Reason, Does.Contain("无敌保护"));
    }
    [TestCase("20","40000001|凯夫卡|BAB9|读条|10000001||3.0000|100|100|0|1",1,"20")]
    [TestCase("263","40000001|BAB9|100|100|0|1",1,"263")]
    [TestCase("25","10000001||E0000000|",2,"25")]
    [TestCase("26","123|状态|5|40000001|敌人|10000001||01|1|1",2,"26")]
    [TestCase("30","123|状态|0|40000001|敌人|10000001||01|1|1",2,"30")]
    [TestCase("27","10000001||||00AB|0",4,"27")]
    [TestCase("35","40000001|敌人|10000001||||0042",4,"35")]
    [TestCase("34","40000001|敌人|40000001|敌人|01",8,"34")]
    [TestCase("271","40000001|1|||99|100|0",8,"271")]
    [TestCase("273","40000001|003F|2|0|0|0",8,"273")]
    [TestCase("M0","00000001|0A",8,"257")]
    [TestCase("M1","40000001|4C34|100|90|0|1",8,"03")]
    [TestCase("M2","40000001|4C34|100|90|0|1",8,"261")]
    [TestCase("M3","40000001|4C34|100|90|0|1",8,"271")]
    [TestCase("M5","40000001|4C34|1E43",8,"65943")]
    [TestCase("M6","40000001|AA01|00FE",8,"266")]
    [TestCase("M8","80000001|39A",8,"33")]
    [TestCase("M9","1|10000001|40000001",4,"29")]
    [TestCase("MA","40000001|4C34|100|90|0|1|40|80",8,"65949")]
    public void SimulatedEventsRespectActCategories(string type, string body, int group, string rawType)
    {
        var value = Map(type, body, group);
        Assert.That(value, Does.StartWith(rawType + "|2026-12-31T11:22:33.4560000+08:00|"));
        Assert.That(ActBatch.ValidLine(value!), Is.True);
        Assert.That(Map(type, body, 15 ^ group), Is.Null);
        if (body.Contains("10000001")) Assert.That(value, Does.Contain("10000001|贤者|"));
    }
    [Test]
    public void ExtendedEventsCarryTheSameActorAndCoordinates()
    {
        var mapper = new ActLogMapper();
        string Extra(string type, string body)
        {
            var raw = mapper.Convert(Input(type, body), 1363, 15, _ => null)!;
            var extra = mapper.Extra(raw)!;
            Assert.That(ActBatch.ValidLine(extra), Is.True);
            return extra;
        }
        Assert.That(ActBatch.ValidLine(ActLogMapper.Combat(true)), Is.True);
        Assert.That(ActBatch.ValidLine(ActLogMapper.Combat(false)), Is.True);
        Assert.That(Extra("M2", "40000000|1EBFB2|100|90|0|1"), Does.Contain("|40000000||1EBFB2|100|90|0|1|"));
        Assert.That(Extra("M3", "40000001|4C38|100|98|0|2"), Does.StartWith("4367|"));
        Assert.That(Extra("35", "40000001|敌人|10000001|队员|||0054"), Does.Contain("|19512|100|98|0|2|10000001|0054|"));
        mapper.Clear();
        Assert.That(mapper.Extra(Map("35", "40000001|敌人|10000001|队员|||0054")!), Is.Null);
    }

    [TestCase("21")]
    [TestCase("22")]
    public void AbilityPreservesTargetAndSequence(string type)
    {
        var f = new string[45];
        f[0] = "40000001"; f[2] = "BAB9"; f[4] = "10000001"; f[42] = "00000042"; f[43] = "0"; f[44] = "1";
        var mapper = new ActLogMapper();
        var line = Map(type, string.Join("|", f))!;
        Assert.That(ActBatch.ValidLine(mapper.Extra(line)!), Is.True);
        f[43] = "1";
        Assert.That(mapper.Extra(Map(type, string.Join("|", f))!), Is.Null);
        var row = line.Split('|');
        Assert.That((row[4], row[7], row[44], row[45], row[46]), Is.EqualTo(("BAB9", "贤者", "00000042", "0", "1")));
    }
    [Test]
    public void NoChatNoCommandsNoStaleOrUnscopedPayloads()
    {
        var config = new Configuration();
        Assert.That(config.ActBridge || config.ActStatistics || config.VoiceHints || config.VoiceCasts, Is.False);
        Assert.That(Map("00", "FFFF|test|chat"), Is.Null);
        Assert.That(Map("20", "bad\n00|test"), Is.Null);
        Assert.That(Map("27", "123"), Is.Null);
        var batch = new ActBatch { client = Guid.NewGuid().ToString("N"), seq = 1, created = 5000,
            lines = [Map("M0", "00000001|0A")!] };
        Assert.That(batch.Valid(5000), Is.False);
        batch.zone = 1363;
        Assert.That(batch.Valid(5000), Is.True);
        Assert.That(batch.Valid(9000), Is.False);
        batch.lines = ["00|2026-12-31T11:22:33.4560000+08:00|FFFF|test|x|0000000000000000"];
        Assert.That(batch.Valid(5000), Is.False);
    }
    [Test]
    public async Task MissingReceiverDoesNotQueueLateSpeechOrThrow()
    {
        using var deadline = new CancellationTokenSource(3000);
        var reply = await ActLink.Exchange(new ActBatch { speech = "test" },
            "IsshoniTest." + Guid.NewGuid().ToString("N"), deadline.Token);
        Assert.That(reply.status, Is.EqualTo("missing"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DetachedPracticePageAndEventsRequireMatchingReceipt(bool matching)
    {
        using var deadline = new CancellationTokenSource(5000);
        var ct = deadline.Token;
        string name = "IsshoniTest." + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var batch = new ActBatch { client = Guid.NewGuid().ToString("N"), seq = 17, zone = 1363,
            lines = [Map("M0", "1|0A")!], created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            page = new PracticeActPage { zone = 1363, count = 1, hits = [new() { action = 42, amount = 100 }] } };
        var send = ActLink.Exchange(batch, name, ct);
        await server.WaitForConnectionAsync(ct);
        var prefix = new byte[4];
        await server.ReadExactlyAsync(prefix, ct);
        var bytes = new byte[BitConverter.ToInt32(prefix)];
        await server.ReadExactlyAsync(bytes, ct);
        using var json = JsonDocument.Parse(bytes);
        Assert.That(json.RootElement.GetProperty("page").GetProperty("hits")[0].GetProperty("amount").GetInt32(), Is.EqualTo(100));
        Assert.That(json.RootElement.GetProperty("lines")[0].GetString(), Does.Contain("|800375D2|1|0A|"));
        var reply = JsonSerializer.SerializeToUtf8Bytes(new ActAck { client = batch.client, seq = matching ? 17 : 16,
            accepted = 1, status = "ok", next = 1 });
        await server.WriteAsync(BitConverter.GetBytes(reply.Length), ct);
        await server.WriteAsync(reply, ct);
        Assert.That((await send).status, Is.EqualTo(matching ? "ok" : "error"));
    }
}
