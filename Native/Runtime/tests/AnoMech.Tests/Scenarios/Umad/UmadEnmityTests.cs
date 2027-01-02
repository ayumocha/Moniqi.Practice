using System.Numerics;
using System.Text.Json;
using AnoMech.Band;
using AnoMech.Control;
using AnoMech.Core.Combat;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using static AnoMech.Core.Game.Party.PartyRole;
using ActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;

namespace AnoMech.Tests;

[TestFixture, NonParallelizable]
public class UmadEnmityTests
{
    private sealed class Seats(bool aiMt, bool aiSt) : IPartyProvider
    {
        public IReadOnlyList<PartySlot?> Roster(uint job)
        {
            var roster = PartyPresets.Standard.Select(p => (PartySlot?)new PuppetSlot(p)).ToArray();
            roster[0] = aiMt ? new BotSlot(PartyPresets.Standard[0]) :
                new PuppetSlot(PartyPresets.Standard[0] with { ClassJob = 32 });
            if (aiSt) roster[1] = new BotSlot(PartyPresets.Standard[1]);
            roster[3] = new PlayerSlot();
            return roster;
        }
    }

    private Game game = null!;
    private TraceLog log = null!;
    private UmadRun run = null!;
    private ILiveEnmity Threat => run;
    private SimEnemy Boss => run.DamageTargets[0];
    private SimCharacter Mt => game.World.Party.Get(MainTank)!;
    private SimCharacter St => game.World.Party.Get(OffTank)!;
    private SimCharacter Dps => game.World.Party.Get(MeleeDpsA)!;
    private SimCharacter Healer => game.World.Party.Get(ShieldHealer)!;
    private Action frame = null!;
    private Action useCaster = null!;
    private Action<byte> setJob = null!;
    private bool priorBot;

    [SetUp]
    public void Install()
    {
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.Level = 100;
        fake.BattleCharas.Player.ClassJob = 40;
        setJob = job => fake.BattleCharas.Player.ClassJob = job;
        useCaster = () => setJob(25);
        game = new Game();
        log = TraceLog.Create(() => game.Events.Elapsed);
        DalamudServices.Install(nameof(Plugin.Log), log);
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        priorBot = DebugBotControl.Enabled;
        DebugBotControl.Enabled = false;
        frame = () => fake.Frame(1f / 30, game.Tick);
        game.ZoneIn(UmadZone.Instance, SessionMode.Local);
        frame();
    }

    private void Start(int phase = 1, bool aiMt = false, bool aiSt = false, int slice = 0)
    {
        run = new UmadRun(phase, slice);
        game.StartScenario(new RunScenarioParams(run, new Seats(aiMt, aiSt), 0, UmadControlDuty.Waymark, 101));
        frame();
        Assert.That(run.DamageTargets, Is.Not.Empty);
    }

    [TearDown]
    public void Close()
    {
        try { game.Dispose(); } finally { DebugBotControl.Enabled = priorBot; }
    }

    private void Provoke(SimCharacter actor, SimEnemy boss) => run.OnMemberAction(actor,
        new(PlayerActionStep.Resolved, ActionType.Action, 7533, boss.GameObjectId.Id));

    [Test]
    public void PendingQuakeKeepsSecondCarrierOutOfEmergencyHealing()
    {
        Start(3);
        Dps.AddStatus(UmadConstants.StatusId.Accretion, 14f);
        foreach (var member in new[] { Mt, St, Healer })
        {
            member.ApplyDamage(member.Health - 1, 7);
            Assert.That(member.Health, Is.EqualTo(1));
        }
        var world = game.World;
        var waiting = UmadNumbers.RecoveryOrder(world, 3, world.Events.Elapsed + 3.1f);
        Assert.That(waiting.Ordered && waiting.Target == null, Is.True);
        Assert.That(UmadNumbers.RecoveryOrder(world, 3, 0).Ordered, Is.False);
    }

    [TestCase(0)]
    [TestCase(50)]
    [TestCase(60)]
    public void PracticeReductionIsPartyOnlyAndLockedAtPull(int percent)
    {
        Plugin.Config.UmadReductionPercent = percent;
        Assert.That(Plugin.Config.ReadAiBonuses().umadReductionPercent, Is.Null);
        Assert.That(Plugin.Config.ReadAiBonuses(true).umadReductionPercent, Is.EqualTo(percent));
        Start(aiMt: true, aiSt: true);
        Plugin.Config.UmadReductionPercent = 11;
        Assert.That(run.PracticeReduction, Is.EqualTo(percent));
        var numbers = (UmadNumbers)game.World.Numbers!;
        Assert.That(numbers.HpScale(Boss), Is.EqualTo(1f));
        foreach (var member in game.World.Party.ActiveMembers())
            Assert.That(numbers.HpScale(member), Is.EqualTo((100 - percent) / 100f));
        Assert.That(game.GodMode, Is.False);
    }

    [TestCase(true, true, 60, 20)]
    [TestCase(false, true, 0, 60)]
    [TestCase(true, false, 60, 60)]
    [TestCase(false, false, 17, 40)]
    public void AiTankReductionOnlyScalesFillSeats(bool aiMt, bool aiSt, int party, int tank)
    {
        Plugin.Config.UmadReductionPercent = party;
        Plugin.Config.UmadAiTankReductionPercent = tank;
        Assert.That(Plugin.Config.ReadAiBonuses().umadAiTankReductionPercent, Is.Null);
        Assert.That(Plugin.Config.ReadAiBonuses(true).umadAiTankReductionPercent, Is.EqualTo(tank));
        Start(aiMt: aiMt, aiSt: aiSt);
        Plugin.Config.UmadAiTankReductionPercent = 0;
        Assert.That(run.AiTankReduction, Is.EqualTo(tank));
        var numbers = (UmadNumbers)game.World.Numbers!;
        Assert.That(numbers.HpScale(Boss), Is.EqualTo(1f));
        foreach (var member in game.World.Party.ActiveMembers())
        {
            var fill = member == Mt && aiMt || member == St && aiSt;
            var expected = (1 - party / 100d) * (fill ? 1 - tank / 100d : 1);
            Assert.That(numbers.HpScale(member), Is.EqualTo(expected).Within(.000001));
            var review = numbers.DescribeHit(member, 100, 150, null, AnoMech.Core.EnemyActions.DamageKind.Magic, [], []);
            Assert.That(review.Contains($"AI 双 T 额外减伤 {tank}%"), Is.EqualTo(fill));
        }
    }

    [Test]
    public void ReviewSeparatesPartySkillsShieldAbsorptionAndPracticeReduction()
    {
        Start();
        var numbers = (UmadNumbers)game.World.Numbers!;
        var report = numbers.DescribeHit(Mt, 73000, 81500, 6000, AnoMech.Core.EnemyActions.DamageKind.Magic,
            [1951], [1195, 1203]);
        Assert.That(report, Does.Contain("73000").And.Contain("81500").And.Contain("6000")
            .And.Contain(Natives.Data.StatusName(1951)).And.Contain(Natives.Data.StatusName(1195))
            .And.Contain(Natives.Data.StatusName(1203)).And.Contain($"练习减伤 {numbers.Reduction}%"));
        Assert.That(numbers.DescribeHit(Healer, 80000, 90000, null, AnoMech.Core.EnemyActions.DamageKind.Magic,
            [], []), Does.Contain("无技能减伤"));
    }

    [Test]
    public void TwinsUseTheThunderCasterAndSaveHealingForAccretion()
    {
        Start(3);
        var at = run.StageStart - run.ReferenceOffset;
        Assert.That(run.GroupSource(at + 70), Is.Null);
        Assert.That(run.GroupSource(at + 116), Is.EqualTo(UmadConstants.BNpcBaseId.Exdeath));
        Assert.That(run.GroupSource(at + 134), Is.EqualTo(UmadConstants.BNpcBaseId.Exdeath));
        Assert.That(run.SaveSupport(at + 130, RegenHealer, 140), Is.True);
        Assert.That(run.SaveSupport(at + 144, RegenHealer, 140), Is.False);
        Assert.That(run.SupportPlan(at + 144, RegenHealer, 24).PrioritizeCleanse, Is.True);
    }

    private sealed class SoloMt : IPartyProvider
    {
        public IReadOnlyList<PartySlot?> Roster(uint job)
        {
            var roster = PartyPresets.Standard.Select(p => (PartySlot?)new BotSlot(p)).ToArray();
            roster[0] = new PlayerSlot();
            return roster;
        }
    }

    [TestCase(19, 28u, 9u, 15u, 3539u)]
    [TestCase(21, 48u, 31u, 37u, 42u)]
    [TestCase(32, 3629u, 3617u, 3623u, 3632u)]
    [TestCase(37, 16142u, 16137u, 16139u, 16145u)]
    public void ManualMtComboWithoutProvoke(byte job, uint stance, uint first, uint second, uint third)
    {
        setJob(job);
        Plugin.Config.UmadDamagePercent = Plugin.Config.UmadHealingPercent = 100;
        run = new UmadRun(1);
        game.StartScenario(new RunScenarioParams(run, new SoloMt(), 0, UmadControlDuty.Waymark, 101));
        frame();
        Assert.That(Mt, Is.SameAs(game.Player));
        Assert.That(game.World.Party.IsBotDriven(Mt), Is.False);
        // Bird PF: aim the first cleave north, away from the ST and the party.
        Mt.SetPosition(Boss.Position + new Vector3(0, 0, -6));
        var driver = game.PartyCombat!;
        ushort sequence = 0;
        void Use(uint action, SimCharacter target)
        {
            var press = new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, action, target.GameObjectId.Id, 0, ++sequence);
            driver.AcceptPlayer(press);
            Assert.That(driver.ReleasePlayer(press), Is.EqualTo(PlayerActionResponseDisposition.Owned), $"action {action}");
        }
        Use(stance, Mt);
        for (var i = 0; i < 30; i++) frame();
        Assert.That(Threat.EnmityHolder(Boss), Is.Null);
        foreach (var action in new[] { first, second, third, first, second, third })
        {
            var before = Threat.Amount(Boss, Mt);
            Use(action, Boss);
            for (var i = 0; i < 80; i++)
            {
                frame();
                if (Threat.EnmityHolder(Boss) is { } lead && lead != Mt)
                    Assert.Fail(string.Join("\n", run.ThreatReview));
            }
            Assert.That(Threat.Amount(Boss, Mt), Is.GreaterThan(before), $"action {action}");
            Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(Mt));
        }
        Assert.That(game.World.SimEvents.Meter.DamageForSeat((int)MeleeDpsA), Is.Positive);
        Assert.That(string.Join("\n", run.ThreatReview), Does.Not.Contain("挑衅"));
        for (var i = 0; i < 100; ++i) frame();
        var trace = string.Join("\n", run.ThreatReview);
        Assert.That(St.IsAlive(), Is.True, trace);
        Assert.That(trace, Does.Contain("ST 挑衅").And.Contain("首刀 MT，二刀 MT"), trace);
    }

    [Test]
    public void ManualMtIdleDoesNotHoldBackPartyIndefinitely()
    {
        Start(aiSt: true);
        Assert.That(run.HoldInput(St), Is.True);
        Assert.That(run.HoldInput(Healer), Is.False);
        for (var i = 0; i < 120; i++) frame();
        Assert.That(run.HoldInput(St), Is.False);
        Assert.That(Threat.Amount(Boss, Mt), Is.Zero);
        Assert.That(Threat.Amount(Boss, St), Is.Positive);
    }

    [Test]
    public void PracticeBoostAndOverhealDoNotBuyThreat()
    {
        Start(aiSt: true);
        Threat.Damage(Boss, Mt, 1000, 7);
        Threat.Damage(Boss, St, 151, 7);
        Assert.That(Threat.Amount(Boss, St), Is.EqualTo(101));
        Threat.Heal(St, 0, 1800);
        Threat.Heal(St, 180, 180);
        Threat.Heal(St, 20, 180);
        Assert.That(Threat.Amount(Boss, St), Is.EqualTo(161));
        Threat.Heal(Healer, 10, 10000);
        Assert.That(Threat.Amount(Boss, Healer), Is.Zero);
        game.Kill((ISimPartyMember)Mt, "test");
        game.Kill((ISimPartyMember)St, "test");
        Assert.That(Threat.Amount(Boss, Healer), Is.EqualTo(5));
    }

    [Test]
    public void TwoHumanTanksCannotInheritFirstPlaceAndDamageDoesNotRequireStance()
    {
        Start();
        Assert.That(Threat.EnmityHolder(Boss), Is.Null);
        Boss.ApplyDamage(1000, 7, source: Dps);
        Boss.ApplyDamage(100, 7, source: Mt);
        Boss.ApplyDamage(200, 7, source: St);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(St));
        Mt.AddStatus(743, sourceObject: Mt.GameObjectId);
        Boss.ApplyDamage(100, 7, source: Mt);
        Assert.That(Threat.Amount(Boss, Mt), Is.EqualTo(1100));
        Mt.RemoveStatus(743, Mt.GameObjectId);
        Boss.ApplyDamage(100, 7, source: Mt);
        Assert.That(Threat.Amount(Boss, Mt), Is.EqualTo(1200));
        Assert.That(PartyEnmity.Seats(game.World, Boss).Take(2), Is.EqualTo(new byte[] { 0, 1 }));
    }

    [Test]
    public void ReplayedOpenerWithDarkKnightBurstDoesNotUndoAiProvoke()
    {
        Start(aiSt: true);
        Mt.AddStatus(743, sourceObject: Mt.GameObjectId);
        Threat.Damage(Boss, Mt, 953224, 7);
        Threat.Damage(Boss, St, 969195, 7);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(Mt));
        var hp = Boss.Health;
        run.PlannedSwap(Boss, OffTank);
        Assert.That(Boss.Health, Is.EqualTo(hp));
        foreach (var hit in new uint[] { 36803, 3847, 31513, 7487 }) Threat.Damage(Boss, Mt, hit, 7);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(St));
        Assert.That(run.SecondBuster(Boss, Mt), Is.SameAs(Mt));
        Assert.That(run.ThreatReview.Last(), Does.Contain("首刀 MT，二刀 MT"));
    }

    [Test]
    public void ShirkIsOnceAndProvokeCannotReplayOrReplaceAnUnrelatedTarget()
    {
        Start();
        Threat.Damage(Boss, Mt, 10000, 7);
        Provoke(St, Boss);
        var after = Threat.Amount(Boss, St);
        Assert.That(after, Is.EqualTo(10000 + UmadRun.ProvokeBonus(19, false)));
        Provoke(St, Boss);
        Assert.That(Threat.Amount(Boss, St), Is.EqualTo(after));
        foreach (var seq in new ushort[] { 9, 9, 10 }) game.World.SimEvents.Threat.Shirk(game.World, Mt, St, seq);
        Assert.That(Threat.Amount(Boss, St), Is.EqualTo(after + 2500));
        Assert.That(Threat.Amount(Boss, Mt), Is.EqualTo(7500));
    }

    [Test]
    public void HumanOffTankHasToProvokeAndAiShirksAfterTheSwap()
    {
        Start(aiMt: true);
        Threat.Damage(Boss, Mt, 10000, 7);
        var before = Threat.Amount(Boss, Mt);
        run.PlannedSwap(Boss, OffTank);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(Mt));
        St.AddStatus(79, sourceObject: St.GameObjectId);
        Provoke(St, Boss);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(St));
        Assert.That(Threat.Amount(Boss, Mt), Is.EqualTo(before * .75m));
        Assert.That(run.ThreatReview.Any(s => s.Contains("MT 退避 → ST")), Is.True);
    }

    [Test]
    public void TwinsHaveSeparateDamageAndShareOnlyEngagedHealing()
    {
        Start(3);
        var other = run.DamageTargets[1];
        Threat.Heal(Healer, 100, 100);
        Assert.That(Threat.Amount(Boss, Healer), Is.Zero);
        Threat.Damage(Boss, Mt, 900, 7);
        Threat.Damage(other, St, 800, 7);
        Threat.Heal(Healer, 100, 100);
        Assert.That(Threat.EnmityHolder(Boss), Is.SameAs(Mt));
        Assert.That(Threat.EnmityHolder(other), Is.SameAs(St));
        Assert.That(Threat.Amount(other, Mt), Is.Zero);
        game.Kill((ISimPartyMember)Mt, "test");
        game.Kill((ISimPartyMember)St, "test");
        Assert.That(Threat.Amount(Boss, Healer), Is.EqualTo(25));
        Assert.That(Threat.Amount(other, Healer), Is.EqualTo(25));
    }

    [Test]
    public void FailedSwapSelectsSecondTankEvenWhenDpsHasMoreDamage()
    {
        Start();
        Threat.Damage(Boss, Mt, 900, 7);
        Threat.Damage(Boss, Dps, 800, 7);
        Threat.Damage(Boss, St, 700, 7);
        Assert.That(run.SecondBuster(Boss, Mt), Is.SameAs(St));
        Assert.That(run.ThreatReview.Last(), Does.Contain("换仇未按预期完成"));
        var result = new RoundResult(Guid.NewGuid(), RoundEnd.Stopped, 1, 1, 0, 20, 0, true, "")
            { Enmity = string.Join('\n', run.ThreatReview) };
        Assert.That(result.Valid, Is.True);
        Assert.That(JsonSerializer.Deserialize<RoundResult>(JsonSerializer.Serialize(result)), Is.EqualTo(result));
        Assert.That((result with { Enmity = new string('\n', 80) }).Valid, Is.False);
        Assert.That((result with { Enmity = new string('x', 129) }).Valid, Is.False);
    }

    [Test]
    public void OnlyDoubleTankDeathReleasesBossToPartyAndProvokeIgnoresNonTanks()
    {
        Start();
        Threat.Damage(Boss, Mt, 500, 7);
        Threat.Damage(Boss, Dps, 9000000, 7);
        Threat.Heal(Healer, 19000000, 19000000);
        Provoke(St, Boss);
        Assert.That(Threat.Amount(Boss, St), Is.EqualTo(500 + UmadRun.ProvokeBonus(19, false)));
        Assert.That(PartyEnmity.Seats(game.World, Boss), Is.EqualTo(new byte[] { 1, 0 }));
        game.Kill((ISimPartyMember)St, "test");
        Assert.That(run.Ranked(Boss), Is.SameAs(Mt));
        Assert.That(run.Ranked(Boss, 2), Is.Null);
        Assert.That(run.SecondBuster(Boss, Mt), Is.SameAs(Mt));
        Assert.That(run.ThreatReview.Last(), Does.Contain("换仇未按预期完成"));
        game.Kill((ISimPartyMember)Mt, "test");
        Assert.That(run.Ranked(Boss), Is.SameAs(Healer));
        Assert.That(run.Ranked(Boss, 2), Is.SameAs(Dps));
        Mt.ReviveFromLimitBreak();
        Threat.Damage(Boss, Mt, 1, 7);
        Assert.That(run.Ranked(Boss), Is.SameAs(Mt));
    }

    [Test]
    public void DeadAndRevivedMainTankMustBuildNewThreat()
    {
        Start();
        Threat.Damage(Boss, Mt, 1000, 7);
        Threat.Damage(Boss, St, 500, 7);
        game.Kill((ISimPartyMember)Mt, "test");
        Assert.That(Mt.Dead, Is.True);
        Assert.That(run.Ranked(Boss), Is.SameAs(St));
        Mt.ReviveFromLimitBreak();
        Assert.That(Mt.IsAlive(), Is.True);
        Assert.That(Threat.Amount(Boss, Mt), Is.Zero);
        Assert.That(run.Ranked(Boss), Is.SameAs(St));
        Assert.That(PartyEnmity.Seats(game.World, Boss), Does.Not.Contain((byte)0));
    }

    [Test]
    public void IdleMainTankDoesNotBlockAiRecovery()
    {
        Start(aiSt: true);
        Threat.Damage(Boss, Dps, 400000, 7);
        for (var i = 0; i < 90; i++) frame();
        Assert.That(run.Ranked(Boss), Is.SameAs(St));
        Assert.That(Threat.Amount(Boss, Mt), Is.Zero);
        Assert.That(run.ThreatReview.Any(s => s.Contains("ST 挑衅")), Is.True);
    }

    [Test]
    public void SkippedOpenerRestoresFiniteSwapStateAndAllowsAnImmediateProvoke()
    {
        Start(slice: 3);
        Assert.That(run.PracticeSlice, Is.EqualTo(3));
        Assert.That(run.Ranked(Boss), Is.SameAs(St));
        Assert.That(run.Ranked(Boss, 2), Is.SameAs(Mt));
        Provoke(Mt, Boss);
        Assert.That(run.Ranked(Boss), Is.SameAs(Mt));
    }

    [TestCase(0, false, "MT", 730)]
    [TestCase(0, true, "MT", 730)]
    [TestCase(3, true, "ST", 920)]
    public void OrdinaryCombatReachesSecondHitWithTheSameTankAndContinues(int slice, bool twoHealers, string tank, int frames)
    {
        if (twoHealers) useCaster();
        DebugBotControl.Enabled = true;
        run = new UmadRun(1, slice);
        var roster = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(run, roster, 0, UmadControlDuty.Waymark, 101));
        var deaths = new List<string>();
        game.PartyMemberKilled += (role, reason, id, _) => deaths.Add($"{game.Events.Elapsed:F2} {role} {id} {reason}");
        for (var i = 0; i < frames && deaths.Count == 0; i++) frame();
        var trace = string.Join(" / ", run.ThreatReview);
        Assert.That(run.ThreatReview.Any(s => s.Contains($"首刀 {tank}，二刀 {tank}")), Is.True, trace);
        Assert.That(deaths, Is.Empty, trace + "\n" + string.Join("\n", log.Lines.Where(s =>
            s.Contains("[Umad]") || s.Contains("MainTank gets status") || s.Contains("[PartyCombat]")).TakeLast(25)));
        Assert.That(game.World.Events.Elapsed, Is.GreaterThan(frames / 30f - 1), trace);
        Assert.That(Threat.Amount(Boss, Mt), Is.GreaterThan(0));
        Assert.That(Threat.Amount(Boss, St), Is.GreaterThan(0));
    }

    [TestCase(1, "激光 / 1毒")]
    [TestCase(2, "踩塔 / 1毒")]
    public void SavedPersonalTargetIsAppliedWhenStartingTheEncounter(int laser, string expected)
    {
        var plan = new UmadAssignments { Mode = UmadPracticeSelectionMode.Manual };
        plan.Set(UmadPick.Laser, ShieldHealer, laser);
        plan.Set(UmadPick.Poison, ShieldHealer, 1);
        Plugin.Config.PracticeUi!.SoloPicks = plan.Encode();
        Start();
        Assert.That(UmadPracticeDirector.Active.LastPullSummary, Does.Contain(expected));
    }

    [TestCase(2, UmadPick.Towers, 2, "B组")]
    [TestCase(3, UmadPick.Number, 8, "8号麻将")]
    [TestCase(3, UmadPick.Line, 2, "黑洞2号土")]
    [TestCase(4, UmadPick.Eye, 1, "1轮石化眼")]
    [TestCase(4, UmadPick.Bomb, 2, "假移动")]
    [TestCase(5, UmadPick.Debuff, 3, "雷易伤")]
    public void SavedLaterStageAssignmentsReachTheMechanic(int stage, object pick, int value, string expected)
    {
        var plan = new UmadAssignments { Mode = UmadPracticeSelectionMode.Manual };
        plan.Set((UmadPick)pick, ShieldHealer, value);
        Plugin.Config.PracticeUi!.SoloPicks = plan.Encode();
        Start(stage);
        Assert.That(UmadPracticeDirector.Active.LastPullSummary, Does.Contain(expected));
    }

    [TestCase("呼啦啦爆炎 (3/4 players in stack)", "分摊人数不足，被波及 · 呼啦啦爆炎 (3/4 人)")]
    [TestCase("a tower taken by fewer than two", "双人塔人数不足，全队受到伤害")]
    [TestCase("扩大大冰封", "扩大大冰封")]
    public void ImpactKeepsConsequencesSeparateFromAttendance(string cause, string expected)
        => Assert.That(BandSession.ImpactReason(cause), Is.EqualTo(expected));

    [Test]
    public void RestartWhileNpcIsCastingDoesNotFeedARetiredModel()
    {
        game.GodMode = true;
        run = new UmadRun();
        game.StartScenario(new RunScenarioParams(run, NpcControlService.For(game).CreateEncounterParty(), 0, UmadControlDuty.Waymark, 101));
        for (var n = 0; n < 440; n++) frame();
        game.Reset();
        frame();
        Assert.That(game.ActiveScenario, Is.Null);
        Assert.That(log.Warnings.Where(s => s.Contains("cleanup failed") ||
            s.Contains("Potency shield failed") || s.Contains("Expected exact shield")), Is.Empty);
        Start();
        Assert.That(run.PartyEngaged, Is.True);
    }

    [Test]
    public void DeclinedSageButtonOnlyConsumesItsOwnResponse()
    {
        Start();
        var driver = game.PartyCombat!;
        var press = new PlayerAction(PlayerActionStep.CastStarted, ActionType.Action, 24312, Mt.GameObjectId.Id, 1.5f, 73);
        driver.AcceptPlayer(press);
        var response = press with { Step = PlayerActionStep.Resolved };
        Assert.That(driver.ReleasePlayer(response with { TargetId = Boss.GameObjectId.Id }), Is.EqualTo(PlayerActionResponseDisposition.Uncertain));
        Assert.That(driver.ReleasePlayer(response), Is.EqualTo(PlayerActionResponseDisposition.Declined));
        Assert.That(driver.ReleasePlayer(response with { SourceSequence = 74 }), Is.EqualTo(PlayerActionResponseDisposition.Uncertain));
    }

    [TestCase(1, ShieldHealer)]
    [TestCase(1, RegenHealer)]
    [TestCase(2, ShieldHealer)]
    public void AttendanceUsesTheSnapshotAndTheAssignedGroup(int phase, PartyRole away)
    {
        var picks = new UmadAssignments { Mode = UmadPracticeSelectionMode.Manual };
        picks.Set(UmadPick.Fire, MainTank, 1);
        Plugin.Config.PracticeUi!.SoloPicks = picks.Encode();
        game.GodMode = true;
        Start(phase);
        var misses = new List<(PartyRole Seat, Vector3 At, string Cause, Vector2? Spot)>();
        run.Penalty += (role, at, cause, spot) =>
        {
            if (cause.StartsWith("TN 火分摊 ", StringComparison.Ordinal) || cause.Contains("双人塔 ")) misses.Add((role, at, cause, spot));
        };
        var outside = new Vector3(-17.6f, 0, -2.6f);
        for (var n = 0; n < 1260 && misses.Count == 0; n++)
        {
            foreach (var actor in game.World.Party.ActiveMembers())
            {
                var role = ((ISimPartyMember)actor).Role;
                actor.SetPosition(phase == 2 ? Vector3.Zero : role == away ? outside :
                    (int)role < 4 ? new Vector3(-5.2f, 0, 2.5f) : new Vector3(5.5f, 0, -2.5f));
            }
            frame();
        }
        if (phase == 1)
        {
            Assert.That(misses, Has.Count.EqualTo(1), string.Join(" / ", misses));
            Assert.That(misses[0].Seat, Is.EqualTo(away), string.Join(" / ", misses));
            Assert.That(Vector3.Distance(misses[0].At, outside), Is.LessThan(.001f));
            var alone = away == ShieldHealer;
            Assert.That(misses[0].Cause, Does.Contain(alone ? "TN 火分摊 1/4" : "TN 火分摊 3/4"));
            if (alone) Assert.That(misses[0].Spot, Is.Null);
            else Assert.That(Vector2.Distance(misses[0].Spot!.Value, new Vector2(-5.2f, 2.5f)), Is.LessThan(.001f));
        }
        else
        {
            Assert.That(misses.Select(m => m.Seat).Distinct().Count(), Is.EqualTo(4));
            Assert.That(misses, Has.Count.EqualTo(4));
            Assert.That(misses.All(m => m.Cause.Contains("双人塔 0/2") && m.Spot != null), Is.True);
        }
    }

    [Test]
    public void ContinuousWithAiTankReduction()
    {
        Plugin.Config.UmadAiTankReductionPercent = 20;
        NormalHealthPull(0);
        Assert.That(run.AiTankReduction, Is.EqualTo(20));
    }

    [Category("UmadNormalHealth")]
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void NormalHealthPull(int phase)
    {
        const int seed = 101;
        TestContext.Out.WriteLine($"Normal HP, seed {seed}, AI damage +{Plugin.Config.UmadDamage}%, AI healing +{Plugin.Config.UmadHealing}%, party reduction {Plugin.Config.UmadReduction}%, AI tank reduction {Plugin.Config.UmadAiTankReduction}%");
        Assert.That(Plugin.Config.UmadDamage, Is.EqualTo(50));
        Assert.That(Plugin.Config.UmadHealing, Is.EqualTo(80));
        Assert.That(Plugin.Config.UmadReduction, Is.EqualTo(60));

        DebugBotControl.Enabled = true;
        run = new UmadRun(Math.Max(phase, 1), 0, phase != 0);
        var roster = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(run, roster, 0, UmadControlDuty.Waymark, seed));
        var deaths = new List<string>();
        game.PartyMemberKilled += (role, reason, id, _) => deaths.Add($"{game.Events.Elapsed:F2} {role} {id} {reason}");
        frame();
        Assert.That(game.GodMode, Is.False);
        Assert.That(game.World.Numbers, Is.TypeOf<UmadNumbers>());
        Assert.That(run.PracticeReduction, Is.EqualTo(Plugin.Config.UmadReduction));
        Assert.That(game.World.Party.ActiveMembers().Count(), Is.EqualTo(8));

        var driver = game.PartyCombat!;
        ushort sequence = 0;
        driver.RequestPlayerInput = (action, player, target, cast) =>
        {
            var accepted = new PlayerAction(cast > 0 ? PlayerActionStep.CastStarted : PlayerActionStep.Resolved,
                ActionType.Action, action, target.GameObjectId.Id, cast, ++sequence);
            driver.AcceptPlayer(accepted);
            void Release() => driver.ReleasePlayer(accepted with { Step = PlayerActionStep.Resolved });
            if (cast > 0) game.Events.AddUnowned(cast, Release); else Release();
            return true;
        };
        var lastStage = run.Stage;
        for (var i = 1; i < 39000 && !run.CanComplete; ++i)
        {
            var time = game.Events.Elapsed;
            frame();
            if (game.Events.Elapsed <= time) break;
            if (i % 900 == 0 || lastStage != run.Stage)
            {
                lastStage = run.Stage;
                TestContext.Out.WriteLine($"P{run.Stage} {game.Events.Elapsed:F2}s deaths={deaths.Count} " +
                    string.Join(" ", run.DamageTargets.Select(b => $"{b.Health}/{b.MaxHealth}")));
            }
        }
        TestContext.Out.WriteLine($"End P{run.Stage} {game.Events.Elapsed:F2}s deaths={deaths.Count} inputs={sequence} {run.TerminalReason} " +
            string.Join(" ", run.DamageTargets.Select(b => $"{b.Health}/{b.MaxHealth}")));
        foreach (var death in deaths.Take(12)) TestContext.Out.WriteLine(death);
        Assert.That(game.GodMode, Is.False);
        Assert.That(sequence, Is.Positive);
        Assert.That(log.Warnings.Where(s => s.Contains("Source event stopped without replay") ||
            s.Contains("Potency shield failed") || s.Contains("Expected exact shield")), Is.Empty);
        Assert.That(run.Cleared || phase is >= 1 and < 5 && run.DrillCompleted, Is.True, run.TerminalReason);
        Assert.That(deaths, Is.Empty);
    }

    [TestCase(false, 101)]
    [TestCase(true, 101)]
    [TestCase(false, 102)]
    [TestCase(true, 102)]
    public void ContinuousWithPlayerInput(bool caster, int seed)
    {
        if (caster) useCaster();
        DebugBotControl.Enabled = true;
        run = new UmadRun();
        var roster = NpcControlService.For(game).CreateEncounterParty();
        game.StartScenario(new RunScenarioParams(run, roster, 0, UmadControlDuty.Waymark, seed));
        var deaths = new List<string>();
        game.PartyMemberKilled += (role, reason, id, _) => deaths.Add($"{game.Events.Elapsed:F2} {role} {id} {reason}");
        frame();
        Assert.That(game.GodMode, Is.False);
        Assert.That(game.World.Numbers, Is.TypeOf<UmadNumbers>());
        Assert.That(run.PracticeReduction, Is.EqualTo(Plugin.Config.UmadReduction));
        Assert.That(game.World.Party.ActiveMembers().Count(), Is.EqualTo(8));
        var boss = Boss;
        var driver = game.PartyCombat!;
        ushort sequence = 0;
        driver.RequestPlayerInput = (action, player, target, cast) =>
        {
            var accepted = new PlayerAction(cast > 0 ? PlayerActionStep.CastStarted : PlayerActionStep.Resolved,
                ActionType.Action, action, target.GameObjectId.Id, cast, ++sequence);
            driver.AcceptPlayer(accepted);
            void Release() => driver.ReleasePlayer(accepted with { Step = PlayerActionStep.Resolved });
            if (cast > 0) game.Events.AddUnowned(cast, Release); else Release();
            return true;
        };
        // Survival through Judgment and the last statue is separate from the boss HP check.
        for (var i = 1; i < 5970 && run.Stage == 1 && !run.CanComplete; ++i) frame();
        TestContext.Out.WriteLine($"End {seed} {game.Events.Elapsed:F2}s HP {boss.Health}/{boss.MaxHealth} " +
            $"({100d * boss.Health / boss.MaxHealth:F2}%) deaths={deaths.Count} inputs={sequence} {run.TerminalReason}");
        Assert.That(sequence, Is.Positive);
        Assert.That(deaths, Is.Empty);
        Assert.That(game.Events.Elapsed, Is.GreaterThan(198.5f));
        Assert.That(boss.Targetable, Is.False, "P1 HP check was not reached.");
        if (run.TerminalReason != null) Assert.That(run.TerminalReason, Does.Contain("P1 狂暴"));
        Assert.That(run.ThreatReview.Any(s => s.Contains("MT 退避 → ST")), Is.True);
        Assert.That(run.ThreatReview.Any(s => s.Contains("ST 退避 → MT")), Is.True);
    }

    [Test]
    public void SupportFollowsDrillClockAndKeepsJudgmentToolsAvailable()
    {
        var drill = new UmadRun(1, 2);
        Assert.That(drill.SupportPlan(drill.StageStart + 1, ShieldHealer, 40).First, Is.EqualTo(24311));
        Assert.That(UmadRun.OpenerSupport(32, ShieldHealer, 40).Reserve, Is.EqualTo(1));
        Assert.That(UmadRun.OpenerSupport(34, ShieldHealer, 40).First, Is.EqualTo(24298));
        Assert.That(UmadRun.OpenerSupport(40, OffTank, 19).HoldDebuff, Is.True);
        Assert.That(UmadRun.OpenerSupport(40, MainTank, 32).HoldDebuff, Is.False);
        Assert.That(UmadRun.OpenerSupport(40, MeleeDpsB, 22).HoldDebuff, Is.True);
        Assert.That(UmadRun.OpenerSupport(58, OffTank, 19).HoldVeil, Is.False);
        Assert.That(UmadRun.OpenerSupport(62, ShieldHealer, 40).Shield, Is.True);
        Assert.That(UmadRun.OpenerSupport(121, ShieldHealer, 28).Recover, Is.True);
        Assert.That(new UmadRun(2).SupportPlan(34, ShieldHealer, 40).First, Is.Zero);
        Assert.That(new PeerUmadEncounter(game.World, drill).SupportPlan(37, ShieldHealer, 40),
            Is.EqualTo(default(PartySupportPlan)));
    }

    [Test]
    public void Level100KeracholeUsesTheSagePartyDefenseContract()
    {
        var rule = CombatEncounterPartyDefense.Find("KERACHOLE", 24298)!;
        Assert.That(CombatEncounterPartyDefense.Supports(CombatEncounterPartyDefense.PartyDefense100, rule.JobId, 100), Is.True);
        Assert.That(CombatEncounterPartyDefense.Supports(CombatEncounterPartyDefense.SageProfile90, rule.JobId, 100), Is.False);
        Assert.That(rule.StatusId, Is.EqualTo(2618));
    }

    [TestCase(19u)]
    [TestCase(21u)]
    [TestCase(32u)]
    [TestCase(37u)]
    public void NeutralPotencyConversionDoesNotRollDamage(uint job)
    {
        Assert.That(UmadRun.ProvokeBonus(job, false), Is.GreaterThan(0));
        Assert.That(UmadRun.ProvokeBonus(job, true), Is.EqualTo(10 * UmadRun.ProvokeBonus(job, false)));
    }
}
