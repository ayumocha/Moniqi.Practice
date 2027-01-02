using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Control;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P4Full;
using AnoMech.Scenarios.Umad.P5Flood;
using AnoMech.Scenarios.Umad.P5Full;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Tests;

[TestFixture]
public sealed class UmadBirdPfFullTests
{
    private const byte BlackMageJobId = 25;

    private static readonly PartyRole[] BirdHdtOrder =
    [
        ShieldHealer,
        RegenHealer,
        PhysRangedDps,
        MeleeDpsB,
        MeleeDpsA,
        CasterDps,
        MainTank,
        OffTank,
    ];

    [Test]
    public void BirdSushiRequiresBothDropsFromAllEightSeats()
    {
        Assert.That(UmadP1FullScenario.AllArrowsCleared(16, 16), Is.True);
        Assert.That(UmadP1FullScenario.AllArrowsCleared(15, 15), Is.False);
        Assert.That(UmadP1FullScenario.AllArrowsCleared(16, 15), Is.False);
        Assert.That(UmadP1FullScenario.AllArrowsCleared(0, 0), Is.False);
        var chapters = UmadTeaching.OverviewForStage(1).Chapters!;
        Assert.That(chapters.Any(c => c.BirdPfSolution.Contains("断传")), Is.True);
    }

    [Test]
    public void BirdSushiOffGridArrowBreaksTransmission()
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.SetSelectedSlice(1, 4);
            director.AutoLoopDrill = false;
            var shifted = false;
            var result = ExecuteUmadStage(1, 174, 39f, (game, elapsed) =>
            {
                if (elapsed is < 16.3f or > 16.5f) return;
                game.World.Party.Get(ShieldHealer)!.SetPosition(Vector3.Zero);
                shifted = true;
            }, enableTeaching: true);
            Assert.That(shifted, Is.True);
            Assert.That(result.Passed, Is.False, result.Summary);
            Assert.That(result.Summary, Does.Contain("三神回转寿司失败").And.Contain($"漏踩坐标 ({0f:F1}, {0f:F1})"));
        }
        finally { director.ResetAll(); }
    }

    [Test]
    public void BirdCycloneHoldsAllEightUntilImpactThenReleasesNumbers()
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.SetSelectedSlice(3, 2);
            director.AutoLoopDrill = false;
            var shift = UmadPracticeDirector.GetSliceSpec(3, 2).ShiftSeconds;
            var stacked = false;
            var released = false;
            var result = ExecuteUmadStage(3, 302, 25f, (game, elapsed) =>
            {
                var time = elapsed + shift - UmadP3FullScenario.PreTargetableDurationSec - UmadP3FullScenario.LimitCutBaseSec;
                if (time is < 20.2f or > 21.3f) return;
                game.World.Teaching.Mode = TeachingMode.FullGuide;
                var cue = game.World.Teaching.ReadOverlay(inCombat: true);
                if (time < 20.55f)
                {
                    Assert.That(cue?.Title, Does.Contain("八人分摊"));
                    var positions = game.World.Party.ActiveMembers().Select(m => m.Position).ToArray();
                    Assert.That(positions, Has.Length.EqualTo(8));
                    Assert.That(positions.Max(a => positions.Max(b => Vector3.Distance(a, b))), Is.LessThan(6f));
                    stacked = true;
                }
                if (time > 21f)
                {
                    Assert.That(cue?.Title, Does.Contain("麻将冲锋"));
                    released = true;
                }
            }, enableTeaching: true);
            Assert.That(result.Passed, Is.True, result.Summary);
            Assert.That(stacked && released, Is.True);
        }
        finally { director.ResetAll(); }
    }

    [Test]
    public void BirdCycloneUsesActualSharesTankLbAndChaosDebuffs()
    {
        var sampled = false;
        var result = ExecuteUmadStage(3, 371, 0.25f, (game, elapsed) =>
        {
            if (sampled || elapsed < 0.05f) return;
            var world = game.World;
            var chaos = world.SpawnEnemy(new(BNpcBaseId.Chaos, Level: 100))!;
            var helper = world.SpawnEnemy(new(BNpcBaseId.Chaos, Level: 1))!;
            var action = UmadActions.FullPartyCyclone.FromDamageOwner(chaos);
            var party = world.Party.ActiveMembers().OrderByDescending(m => m == world.Party.Get(ShieldHealer)).ToArray();
            Assert.That(party, Has.Length.EqualTo(8));
            var healer = party[0];
            EnemyActionContext Snapshot(int count)
            {
                var members = party.Take(count).ToArray();
                var ctx = new EnemyActionContext(action, helper, healer, helper.Placement(), world.Party,
                    0, new UmadNumbers(world), new Rng(911), world) { Hits = members };
                action.Effects[0].Apply(ctx, members);
                return ctx;
            }
            uint Amount(int count) => Snapshot(count).Outcomes.First().Damage!.Value.Amount;
            var eight = Amount(8);
            Assert.That(eight, Is.Positive);
            Assert.That(Amount(2), Is.EqualTo(4d * eight).Within(3));
            healer.AddStatus(196, 8f);
            Assert.That(Amount(8), Is.EqualTo(.2 * eight).Within(1));
            Assert.That(Snapshot(1).IsKilled(healer), Is.True);
            healer.AddStatus(StatusId.WindResistanceDownII, .96f);
            Assert.That(Amount(8), Is.EqualTo(eight).Within(1));
            chaos.AddStatus(1193, 10f);
            Assert.That(Amount(8), Is.EqualTo(.9 * eight).Within(1));
            helper.AddStatus(1193, 10f);
            Assert.That(Amount(8), Is.EqualTo(.9 * eight).Within(1));
            sampled = true;
        });
        Assert.That(result.Passed, Is.True, result.Summary);
        Assert.That(sampled, Is.True);
    }

    [Test]
    public void BirdForsakenFollowsBaitsAndReplaysWithoutReusingHoles()
    {
        Vector3[] route = [new(-7, 0, 7), new(-7, 0, -7), new(7, 0, -7), new(7, 0, 7)];
        var variants = new HashSet<byte>();
        var cardinals = new HashSet<byte>();
        for (var seed = 1; seed <= 64; seed++)
        {
            var arena = new UmadForsakenState(new Rng(seed));
            var replay = new UmadForsakenState(new Rng(seed));
            var indices = new HashSet<byte>();
            for (var i = 0; i < 4; i++)
            {
                var wave = arena.Snapshot(route[i], route[i]);
                Assert.That(wave, Is.EqualTo(replay.Snapshot(route[i], route[i])));
                Assert.That(indices.Add(wave.First.Index) && indices.Add(wave.Second.Index), Is.True);
                Assert.That(Vector3.Distance(wave.Yellow, route[i]), Is.LessThan(.5f));
                if (i == 0)
                {
                    Assert.That(wave.First.Index, Is.EqualTo(0x1C));
                    Assert.That(wave.Second.Index, Is.EqualTo(0x14));
                }
                if (i == 1)
                {
                    Assert.That(wave.First.Index, Is.EqualTo(0x1B));
                    Assert.That(wave.Second.Diagonal, Is.True);
                    variants.Add(wave.Second.Index);
                }
                if (i == 2)
                {
                    Assert.That(wave.Second.Diagonal, Is.True);
                    cardinals.Add(wave.First.Index);
                }
                if (i == 3)
                {
                    Assert.That(wave.First.Diagonal || wave.Second.Diagonal, Is.False);
                    Assert.That(Vector3.Distance(wave.First.Ground, route[i]), Is.LessThan(Vector3.Distance(wave.Second.Ground, route[i])));
                }
            }
        }
        Assert.That(variants, Is.EquivalentTo(new byte[] { 0x19, 0x1A }));
        Assert.That(cardinals, Is.EquivalentTo(new byte[] { 0x15, 0x16 }));
    }

    [Test]
    public void BirdForsakenOffRouteBaitsSnapAndConflictingYellowMovesToDiagonal()
    {
        var arena = new UmadForsakenState(new Rng(19));
        var east = new Vector3(12, 0, 1);
        var one = arena.Snapshot(new(8, 0, -6), east);
        Assert.That(one.First.Index, Is.EqualTo(0x1A));
        Assert.That(one.Yellow.Z, Is.Zero);
        Assert.That(one.Yellow.X, Is.InRange(9f, 10f));
        arena.Snapshot(new(-8, 0, -6), east);
        var three = arena.Snapshot(east, east);
        Assert.That(three.First.Index, Is.EqualTo(0x15));
        Assert.That(three.Yellow.X, Is.EqualTo(6.75f).Within(.001f));
        Assert.That(three.Yellow.Z, Is.EqualTo(6.75f).Within(.001f));
        var four = arena.Snapshot(new(-12, 0, 0), new(0, 0, -10));
        Assert.That(four.First.Index, Is.EqualTo(0x17));
        Assert.That(four.Second.Index, Is.AnyOf((byte)0x16, (byte)0x18));
    }

    [Test]
    public void P3BlackHoleDefaultPriorityMatchesBirdHdt()
    {
        var overrides = new UmadP3FullStateOverrides();
        Assert.That(overrides.TetherPriority, Is.EqualTo(BlackHoleTetherPriority.Hdt));

        for (var seed = 1; seed <= 20; seed++)
        {
            var (passed, summary) = ExecuteUmadStage(
                stage: 3,
                seed: seed,
                stopAt: 0.2f,
                probe: (game, elapsed) =>
                {
                    if (elapsed < 0.04f || elapsed > 0.08f) return;
                    var state = new UmadP3FullState(game.World, new UmadP3FullStateOverrides());
                    Assert.That(state.TetherPriority, Is.EqualTo(BlackHoleTetherPriority.Hdt));
                    var seats = state.BuildBlackHolePrioritySeats();
                    AssertRankOrder(seats[4], seats[0], seats[3]);
                    AssertRankOrder(seats[5], seats[1], seats[7]);
                    AssertRankOrder(seats[6], seats[2]);
                });
            Assert.That(passed, Is.True, summary);
        }
    }

    [Test]
    public void UmadControlDutyDisplaysBirdPfStrategyName()
    {
        var run = new UmadRun(1);
        Assert.That(run.AiStrats[0].Name, Is.EqualTo("国服野队 · 鸟野一套"));
    }

    [Test]
    public void UmadTeachingCoversAllFiveStagesWithModesAndMistakeReview()
    {
        for (var stage = 1; stage <= 5; stage++)
        {
            var ov = UmadTeaching.OverviewForStage(stage);
            Assert.That(ov.PhaseTitle, Is.Not.Empty);
            Assert.That(ov.StrategyTag, Does.Contain("鸟野一套"));
            Assert.That(ov.Bullets.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(ov.Chapters, Is.Not.Null);
            Assert.That(ov.Chapters!.Count, Is.GreaterThanOrEqualTo(5), $"P{stage} should have a rich multi-chapter zero-guide handbook");
            foreach (var ch in ov.Chapters)
            {
                Assert.That(ch.Title, Is.Not.Empty);
                Assert.That(ch.Principle, Is.Not.Empty);
                Assert.That(ch.WatchFor, Is.Not.Empty);
                Assert.That(ch.BirdPfSolution, Is.Not.Empty);
            }
        }

        // Verify raw English simulator failure strings are always localized to actionable Chinese.
        Assert.Multiple(() =>
        {
            var expired = MechanicTeaching.LocalizeCause("Arrow soak failed: arrow expired unused at t=179.97s");
            Assert.That(expired, Does.Contain("箭头超时未踩").And.Not.Contain("Arrow soak failed"));
            var nonConfused = MechanicTeaching.LocalizeCause("Arrow soak failed: RegenHealer triggered an arrow while not Confused at t=182.26s");
            Assert.That(nonConfused, Does.Contain("非混乱误踩箭头").And.Contain("H1").And.Not.Contain("RegenHealer"));
            var collided = MechanicTeaching.LocalizeCause("Arrow soak failed: two arrows collided at t=164.00s");
            Assert.That(collided, Does.Contain("箭头相撞"));
            var rock = MechanicTeaching.LocalizeCause("MeleeDpsA Rock Bullet clipped ShieldHealer");
            Assert.That(rock, Does.Contain("岩石弹炸到队友").And.Contain("D1").And.Contain("H2"));
            var puddle = MechanicTeaching.LocalizeCause("stepped into a gravity puddle before it became clearable");
            Assert.That(puddle, Does.Contain("提前踩黑泥"));
            var vuln = MechanicTeaching.LocalizeCause("咏唱危机·散碎 (had vuln up debuff)");
            Assert.That(vuln, Does.Contain("携带易伤吃二连").And.Not.Contain("had vuln up"));
        });

        // Verify live lessons, callouts, facing arrows, points, quiz mode, briefings, and mistake review on every stage.
        AssertStageTeaching(stage: 1, seed: 101, stopAt: 190f, expectFacing: true, expectCallouts: true, expectBadge: true, minLessons: 14);
        AssertStageTeaching(stage: 2, seed: 201, stopAt: 168f, expectFacing: false, expectCallouts: true, expectBadge: false, minLessons: 12);
        AssertStageTeaching(stage: 3, seed: 301, stopAt: 294f, expectFacing: true, expectCallouts: true, expectBadge: true, minLessons: 16);
        AssertStageTeaching(stage: 4, seed: 401, stopAt: 124f, expectFacing: true, expectCallouts: true, expectBadge: true, minLessons: 10);
        AssertStageTeaching(stage: 5, seed: 501, stopAt: 190f, expectFacing: false, expectCallouts: true, expectBadge: true, minLessons: 12);
    }

    [Test]
    public void UmadRaidbossLogEmitsU7bEssentialEventsAcrossAllStages()
    {
        var dumpDir = Environment.GetEnvironmentVariable("UMAD_RAIDBOSS_DUMP_DIR");
        if (!string.IsNullOrEmpty(dumpDir)) Directory.CreateDirectory(dumpDir);

        (int Stage, int Seed, float StopAt, string[] RequiredPrefixes)[] specs =
        [
            (1, 101, 195f, ["MA|", "35|", "27|", "263|", "26|"]),
            (2, 201, 170f, ["20|", "M0|", "27|", "M2|"]),
            (3, 301, 295f, ["20|", "M1|", "M2|", "M9|", "35|", "26|"]),
            (4, 401, 125f, ["20|", "26|", "27|", "263|"]),
            (5, 501, 195f, ["M8|", "20|", "M2|", "MA|", "26|", "263|"]),
        ];

        foreach (var (stage, seed, stopAt, required) in specs)
        {
            var captured = new List<(float Elapsed, string Line)>();
            var seenSerial = 0;
            var partyIds = new List<string>();
            var (passed, summary) = ExecuteUmadStage(
                stage: stage,
                seed: seed,
                stopAt: stopAt,
                probe: (game, elapsed) =>
                {
                    game.World.Raidboss.Request();
                    if (partyIds.Count == 0)
                    {
                        foreach (var (role, m) in game.World.Party.FilledSlots())
                            partyIds.Add($"{(int)role}|{m.EntityId:X8}|{(m.Proxy?.ClassJob ?? 0)}");
                    }
                    var ev = game.World.Raidboss.Read("audit", 1363);
                    if (ev?.lines is not { Length: > 0 } batch || ev.last <= seenSerial) return;
                    var start = ev.last - batch.Length;
                    for (var i = Math.Max(0, seenSerial - start); i < batch.Length; i++)
                        captured.Add((elapsed, batch[i]));
                    seenSerial = ev.last;
                });

            Assert.That(passed, Is.True, summary);
            foreach (var prefix in required)
                Assert.That(captured.Any(x => x.Line.StartsWith(prefix, StringComparison.Ordinal)), Is.True,
                    $"P{stage} missing RaidbossLog prefix '{prefix}' (captured {captured.Count} lines)");

            if (!string.IsNullOrEmpty(dumpDir))
            {
                var path = Path.Combine(dumpDir, $"umad_p{stage}.log");
                using var sw = new StreamWriter(path, false, System.Text.Encoding.UTF8);
                sw.WriteLine("#PARTY:" + string.Join(";", partyIds));
                foreach (var (elapsed, line) in captured)
                    sw.WriteLine($"{elapsed:F3}\t{line}");
            }
        }
    }

    private static void AssertStageTeaching(
        int stage,
        int seed,
        float stopAt,
        bool expectFacing,
        bool expectCallouts,
        bool expectBadge,
        int minLessons)
    {
        var titles = new HashSet<string>();
        var briefings = new List<string>();
        var sawPoint = false;
        var sawFacing = false;
        var sawCallouts = false;
        var sawBadge = false;
        var sawAlternateNote = false;
        var sawQuizHidden = false;
        var sawQuizRevealed = false;
        var verifiedMistake = false;

        var (passed, summary) = ExecuteUmadStage(
            stage: stage,
            seed: seed,
            stopAt: stopAt,
            probe: (game, elapsed) =>
            {
                var teaching = game.World.Teaching;
                if (!teaching.Enabled)
                {
                    teaching.Enabled = true;
                    teaching.BriefEnabled = true;
                }

                teaching.DrainBriefings((_, _, title, instr) =>
                {
                    var text = instr(game.World.Party.PlayerRole);
                    Assert.That(text, Is.Not.Empty, $"P{stage} briefing empty for {title}");
                    briefings.Add(title);
                });

                teaching.Mode = TeachingMode.FullGuide;
                var snap = teaching.ReadOverlay(inCombat: true);
                if (snap == null || snap.PrePull) return;

                if (!string.IsNullOrEmpty(snap.Principle) && !string.IsNullOrEmpty(snap.WatchFor) &&
                    !string.IsNullOrEmpty(snap.Rule) && !string.IsNullOrEmpty(snap.Instruction))
                {
                    titles.Add(snap.Title);
                    Assert.That(Regex.IsMatch(snap.Instruction, @"\d+\.\ds"), Is.False,
                        $"P{stage} lesson '{snap.Title}' contains stale relative timestamp: {snap.Instruction}");
                }
                if (snap.HasPoint) sawPoint = true;
                if (snap.Facing != null) sawFacing = true;
                if (snap.Callouts.Count > 0) sawCallouts = true;
                if (!string.IsNullOrEmpty(snap.ActionBadge)) sawBadge = true;
                if (!string.IsNullOrEmpty(snap.AlternateNote)) sawAlternateNote = true;

                // Verify legacy IPC TeachingFrame stays populated whenever a lesson or point is active.
                if (snap.Duration > 0f || snap.HasPoint)
                {
                    var frame = teaching.Read();
                    Assert.That(frame, Is.Not.Null, $"P{stage} TeachingFrame null at t={elapsed:F2}");
                    Assert.That(frame!.instruction, Is.Not.Empty);
                }

                // Verify QuizPractice masks early and reveals late.
                teaching.Mode = TeachingMode.QuizPractice;
                var quizSnap = teaching.ReadOverlay(inCombat: true);
                if (quizSnap != null)
                {
                    if (quizSnap.QuizHidden) sawQuizHidden = true;
                    else if (quizSnap.Duration > 0.1f && quizSnap.Remaining > 0f && quizSnap.Remaining <= 2.4f) sawQuizRevealed = true;
                }
                teaching.Mode = TeachingMode.FullGuide;

                if (!verifiedMistake && elapsed > 30f && titles.Count > 0)
                {
                    teaching.RecordMistake(game.World.Party.PlayerRole, "测试失误", preventedByGodMode: true);
                    var reviewSnap = teaching.ReadOverlay(inCombat: true);
                    Assert.That(reviewSnap?.Mistake, Is.Not.Null);
                    Assert.That(reviewSnap!.Mistake!.PreventedByGodMode, Is.True);
                    Assert.That(reviewSnap.Mistake.ExpectedAction, Is.Not.Empty);
                    teaching.DismissMistake();
                    Assert.That(teaching.ReadOverlay(inCombat: true)?.Mistake, Is.Null);
                    verifiedMistake = true;
                }
            });

        Assert.That(passed, Is.True, $"P{stage} teaching run failed: {summary}");
        Assert.That(titles.Count, Is.GreaterThanOrEqualTo(minLessons), $"P{stage} lessons seen: {titles.Count}");
        Assert.That(briefings.Count, Is.GreaterThanOrEqualTo(minLessons), $"P{stage} briefings emitted: {briefings.Count}");
        Assert.That(sawPoint, Is.True, $"P{stage} never emitted a floor target point");
        Assert.That(sawQuizHidden, Is.True, $"P{stage} QuizPractice never masked an early lesson");
        Assert.That(sawQuizRevealed, Is.True, $"P{stage} QuizPractice never revealed a late lesson");
        Assert.That(verifiedMistake, Is.True, $"P{stage} mistake review check did not run");
        Assert.That(sawAlternateNote, Is.True, $"P{stage} never emitted alternate-branch teaching note");
        if (expectFacing) Assert.That(sawFacing, Is.True, $"P{stage} never emitted a 3D facing arrow");
        if (expectCallouts) Assert.That(sawCallouts, Is.True, $"P{stage} never emitted 3D world callouts");
        if (expectBadge) Assert.That(sawBadge, Is.True, $"P{stage} never emitted an action badge");
    }

    [Test]
    public void UmadPracticeDirectorSmartRotationCoversAllBranches()
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.SmartRotation;

            // P1: 2 pulls cover 100% (16/16) of tracked branches
            for (var i = 0; i < 2; i++)
                Assert.That(ExecuteUmadStage(1, 1000 + i, 0.2f).Passed, Is.True);
            var p1 = director.GetCoverage(1);
            Assert.That(p1.SeenCount, Is.EqualTo(p1.TotalCount), $"P1 coverage {p1.SeenCount}/{p1.TotalCount}");

            // P2: 2 pulls cover 100% (6/6)
            for (var i = 0; i < 2; i++)
                Assert.That(ExecuteUmadStage(2, 2000 + i, 0.2f).Passed, Is.True);
            var p2 = director.GetCoverage(2);
            Assert.That(p2.SeenCount, Is.EqualTo(p2.TotalCount), $"P2 coverage {p2.SeenCount}/{p2.TotalCount}");

            // P3: 3 pulls cover 100% (9/9)
            for (var i = 0; i < 3; i++)
                Assert.That(ExecuteUmadStage(3, 3000 + i, 0.2f).Passed, Is.True);
            var p3 = director.GetCoverage(3);
            Assert.That(p3.SeenCount, Is.EqualTo(p3.TotalCount), $"P3 coverage {p3.SeenCount}/{p3.TotalCount}");

            // P4: 3 pulls cover 100% (10/10)
            for (var i = 0; i < 3; i++)
                Assert.That(ExecuteUmadStage(4, 4000 + i, 0.2f).Passed, Is.True);
            var p4 = director.GetCoverage(4);
            Assert.That(p4.SeenCount, Is.EqualTo(p4.TotalCount), $"P4 coverage {p4.SeenCount}/{p4.TotalCount}");

            // P5: 4 pulls cover 100% (10/10, including all 4 Celestriad roles)
            for (var i = 0; i < 4; i++)
                Assert.That(ExecuteUmadStage(5, 5000 + i, 0.2f).Passed, Is.True);
            var p5 = director.GetCoverage(5);
            Assert.That(p5.SeenCount, Is.EqualTo(p5.TotalCount), $"P5 coverage {p5.SeenCount}/{p5.TotalCount}");
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [Test]
    public void UmadPracticeDirectorManualOverridesAndLockedSeedWork()
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;

            // P1 manual override check
            director.Manual.P1Gi1Tether = TriChoice.A;
            director.Manual.P1Gi1Fire = TriChoice.A;
            director.Manual.P1Gi1Laser = TriChoice.A;
            director.Manual.P1Gi1Trap1 = TriChoice.A;
            director.Manual.P1Gi3Arrows = TriChoice.A;
            director.Manual.P1Gi3Will = TriChoice.A;
            director.Manual.P1Gi3Gaze = TriChoice.B;
            Assert.That(ExecuteUmadStage(1, 6101, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Does.Contain("连线").And.Contain("分摊").And.Contain("激光").And.Contain("1毒").And.Contain("同向箭").And.Contain("混乱").And.Contain("黄眼"));

            // P2 manual override check (B group + Future end + East safe)
            director.Manual.P2Group = TriChoice.B;
            director.Manual.P2LastEnd = TriChoice.B;
            director.Manual.P2FirstWing = TriChoice.B;
            Assert.That(ExecuteUmadStage(2, 6201, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Does.Contain("B组").And.Contain("未来穿C").And.Contain("躲东"));

            // P3 manual override check (Fire + Headwind + #5 + Line 2 + Tower first)
            director.Manual.P3Element = P3PlayerElementOverride.Fire;
            director.Manual.P3Wind = P3PlayerWindOverride.Headwind;
            director.Manual.P3PlayerNumber = 5;
            director.Manual.P3BlackHoleLine = P3LineChoice.Line2;
            director.Manual.P3StompOrder = TriChoice.B;
            Assert.That(ExecuteUmadStage(3, 6301, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Does.Contain("火点名").And.Contain("混沌之风(背对)").And.Contain("5号麻将").And.Contain("黑洞2号土").And.Contain("先塔后分摊"));

            // P4 manual override check (AllaganField + Fake flood + Eye + Fake gaze)
            director.Manual.P4FloodDebuff = TriChoice.B;
            director.Manual.P4FloodTruth = TriChoice.B;
            director.Manual.P4Gaze1Role = TriChoice.A;
            director.Manual.P4Gaze1Truth = TriChoice.B;
            Assert.That(ExecuteUmadStage(4, 6401, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Does.Contain("亚拉戈").And.Contain("锅假").And.Contain("1轮石化眼"));

            // P5 manual override check (CCW Flood + Celestriad Free + Earth)
            director.Manual.P5FloodRotation = TriChoice.B;
            director.Manual.P5Orch1Holy = TriChoice.A;
            director.Manual.P5CelestriadDebuff = P5CelestriadChoice.Free;
            director.Manual.P5CelestriadSet1 = TriChoice.B;
            Assert.That(ExecuteUmadStage(5, 6501, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Does.Contain("逆时针").And.Contain("无易伤闲人").And.Contain("地震(外)"));

            // LockedSeed keeps identical SmartRotation pull on retry
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.SmartRotation;
            Assert.That(ExecuteUmadStage(2, 7777, 0.2f).Passed, Is.True);
            var firstPull = director.LastPullSummary;
            director.LockedSeed = 7777;
            Assert.That(ExecuteUmadStage(2, 7777, 0.2f).Passed, Is.True);
            Assert.That(director.LastPullSummary, Is.EqualTo(firstPull), "LockedSeed should reproduce identical SmartRotation pull");
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [Test]
    public void BirdTeachingKeepsRelativeSidesAndPerSoakerMarks()
    {
        var spread = UmadTeaching.OverviewForStage(1).Chapters!.Single(c => c.Title.Contains("连线击退与冰火"));
        Assert.That(spread.BirdPfSolution, Does.Contain("面向BOSS，MT组左、ST组右"));
        foreach (int round in new[] { 1, 2, 3, 4, 5, 6 })
        {
            var rule = UmadTeaching.TowerRefreshRule(round);
            Assert.That(rule, Does.Contain("闲人保留"));
            Assert.That(rule, Does.Contain(round % 2 == 0 ? "3扇、3钢、2摊" : "4扇、4钢"));
        }
        Assert.That(UmadTeaching.TowerRefreshRule(7), Does.Contain("B组").And.Contain("A组保留"));
        Assert.That(UmadTeaching.TowerRefreshRule(8), Does.Contain("全队标记清空"));
    }

    [Test]
    public void BirdReviewEmbraceAndLastTowersUseTheirOwnPlans()
    {
        Assert.That(UmadTeaching.EmbracePlan(UltimateEmbraceMode.DualTankShare), Does.Contain("分摊"));
        Assert.That(UmadTeaching.EmbracePlan(UltimateEmbraceMode.MtSolo), Does.StartWith("MT").And.Contain("无敌单吃"));
        Assert.That(UmadTeaching.EmbracePlan(UltimateEmbraceMode.StSolo), Does.StartWith("ST").And.Contain("挑衅"));
        for (int i = 0; i < 3; i++)
        {
            Assert.That(UmadTeaching.EndPlan(i, true), Does.Contain("新塔之间"));
            Assert.That(UmadTeaching.EndPlan(i, false), Does.Contain("新塔对面"));
        }
        Assert.That(UmadTeaching.EndPlan(3, true), Does.Contain("留在A").And.Not.Contain("新塔"));
        Assert.That(UmadTeaching.EndPlan(3, false), Does.Contain("A点集合引导再穿C").And.Not.Contain("新塔"));
    }

    [TestCase(0u, 669990u)]
    [TestCase(65000u, 19990u)]
    [TestCase(66000u, 9990u)]
    [TestCase(66999u, 0u)]
    [TestCase(70000u, 0u)]
    public void BirdReviewFieldInvertsBeforeMultiplication(uint damage, uint inverted)
    {
        Assert.That(UmadP4FullScenario.FieldDamage(false, damage), Is.EqualTo(inverted));
        Assert.That(UmadP4FullScenario.FieldDamage(true, damage), Is.EqualTo(damage * 10));
    }

    [Test]
    public void BirdReviewStoppedNpcFailsFakeBomb()
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.SetSelectedSlice(4, 2);
            director.AutoLoopDrill = false;
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P4Gaze1Truth = TriChoice.B;
            var shift = UmadPracticeDirector.GetSliceSpec(4, 2).ShiftSeconds;
            var result = ExecuteUmadStage(4, 401, 76f + UmadP4FullScenario.PreKefkaSaysOffsetSec - shift, (game, elapsed) =>
            {
                var ks = elapsed + shift - UmadP4FullScenario.PreKefkaSaysOffsetSec;
                if (ks is < 70.9f or > 71.4f) return;
                foreach (var npc in game.World.Party.ActiveMembers().OfType<SimNpc>())
                    npc.StopMoving();
            }, enableTeaching: true);
            Assert.That(result.Passed, Is.False);
            Assert.That(result.Summary, Does.Contain($"action={ActionId.DeathBomb}"));
        }
        finally { director.ResetAll(); }
    }

    [Test]
    public void BirdReviewBothTankSwapsPrecedeDepartureAndAllFourStacksWaitForImpact()
    {
        var swaps = new HashSet<float>();
        var samples = new HashSet<int>();
        float[] waves = [159.61f, 167.81f, 175.96f, 184.11f];
        var result = ExecuteUmadStage(5, 501, 191f, (game, elapsed) =>
        {
            foreach (var start in new[] { UmadP5FullScenario.Orchestra1BaseSec, UmadP5FullScenario.Orchestra2BaseSec })
            {
                if (elapsed - start is < 9.3f or > 9.49f || !swaps.Add(start)) continue;
                var run = (UmadRun)game.ActiveScenario!;
                var holder = ((IPartyEnmitySource)run).EnmityHolder(run.DamageTargets.Single());
                Assert.That(holder?.HasStatus(StatusId.OrchestraHolyStatus), Is.True);
            }
            for (var i = 0; i < waves.Length; i++)
            {
                var delta = elapsed - waves[i];
                if (delta is < 0 or > 6.5f) continue;
                var sample = delta switch { >= 6.1f => 2, >= 5.3f => 1, >= 1f => 0, _ => -1 };
                if (sample < 0 || !samples.Add(i * 3 + sample)) continue;
                game.World.Teaching.Mode = TeachingMode.FullGuide;
                var instruction = game.World.Teaching.ReadOverlay(inCombat: true)?.Instruction;
                Assert.That(instruction, Does.Contain(sample < 2 ? $"第{i + 1}轮" : i == 3 ? "全部结束" : $"第{i + 2}轮"));
            }
        }, enableTeaching: true);
        Assert.That(result.Passed, Is.True, result.Summary);
        Assert.That(swaps, Has.Count.EqualTo(2));
        Assert.That(samples, Has.Count.EqualTo(12));
    }

    [Test]
    public void FirstFirewallEndsAtLargeThunderAndLimitCutFillsEightGaps()
    {
        var samples = new List<int>();
        const float intro = UmadP3FullScenario.PreTargetableDurationSec;
        var result = ExecuteUmadStage(3, 301, intro + 36f, (game, elapsed) =>
        {
            if (samples.Count == 2 || elapsed - intro < (samples.Count == 0 ? 34.5f : 34.8f)) return;
            samples.Add(game.World.Party.ActiveMembers().Count(m =>
                m.HasStatus(StatusId.EpicHero) || m.HasStatus(StatusId.FatedHero)));
            if (samples.Count != 2) return;
            foreach (var fire in new[] { 1, 3, 5, 7 })
            {
                var spread = new UmadP3FullState(game.World, new() { FireSpot = fire });
                Assert.That(spread.FireSpreadSpot(ShieldHealer), Is.EqualTo((fire + 1) % 8));
                Assert.That(spread.FireSpreadSpot(CasterDps), Is.EqualTo(fire - 1));
            }
            foreach (var cw in new[] { true, false })
            {
                var state = new UmadP3FullState(game.World, new() { StartSpot = 4, Clockwise = cw });
                for (var k = 0; k < 8; k++)
                {
                    var angle = (cw ? 1 : -1) * (22.5f + k * 45f) * MathF.PI / 180f;
                    var expected = new Vector2(MathF.Sin(angle), MathF.Cos(angle));
                    Assert.That(Vector2.Distance(UmadP3FullState.OnCircle2(state.SafeHeading(k), 1), expected),
                        Is.LessThan(0.001f), $"cw={cw}, number={k + 1}");
                }
            }
        });
        Assert.That(result.Passed, Is.True, result.Summary);
        Assert.That(samples, Is.EqualTo(new[] { 8, 0 }));
        var chapters = UmadTeaching.OverviewForStage(3).Chapters!;
        Assert.That(chapters.Any(c => c.WatchFor.Contains("开始读条钢铁【暴雷】时解除")), Is.True);
        Assert.That(chapters.Any(c => c.BirdPfSolution.Contains("1号偏22.5°，之后每号隔45°")), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CrowdGazeBadgeAndArrowAgreeWithBothEyeChecks(bool real)
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P4Gaze1Truth = real ? TriChoice.A : TriChoice.B;
            director.Manual.P4Gaze1Role = TriChoice.B;
            var seen = new HashSet<string>();
            var result = ExecuteUmadStage(4, 401, 124f, (game, _) =>
            {
                var teaching = game.World.Teaching;
                teaching.Mode = TeachingMode.FullGuide;
                var snap = teaching.ReadOverlay(inCombat: true);
                if (snap == null || !snap.Title.Contains("轮石化眼") || snap.Facing == null || !seen.Add(snap.Title)) return;
                var isReal = snap.Title.Contains("真眼");
                if (snap.Title.Contains("第1轮"))
                {
                    Assert.That(isReal, Is.EqualTo(real));
                    Assert.That(snap.ActionBadge, Does.Contain("人群"));
                }
                Assert.That(snap.Facing.Away, Is.EqualTo(isReal));
                if (snap.ActionBadge?.Contains("人群") != true) return;
                var direction = isReal ? "背对" : "面向双眼";
                Assert.That(snap.ActionBadge, Does.Contain(direction));
                Assert.That(snap.Instruction, Does.Contain(direction));
                Assert.That(snap.Facing.Label, Does.Contain(direction));
            }, enableTeaching: true);
            Assert.That(result.Passed, Is.True, result.Summary);
            Assert.That(seen, Has.Count.EqualTo(2));
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [Test]
    public void ForcedFloodRoutesFollowBothDiagonals()
    {
        int[] steps = [0, 1, 2, 2];
        foreach (var ne in new[] { FloodDirection.Forward, FloodDirection.Reversed })
        foreach (var nw in new[] { FloodDirection.Forward, FloodDirection.Reversed })
        foreach (var clockwise in new[] { false, true })
        {
            var state = new UmadP5FloodState(new Rng(12), new()
            {
                LineNeSw = ne, LineNwSe = nw, RotationClockwise = clockwise,
            });
            Assert.That(state.RotationClockwise, Is.EqualTo(clockwise));
            for (var tick = 0; tick < 4; tick++)
            {
                var q = UmadP5FloodAi.QuadrantAt(state, tick);
                Assert.That(q, Is.EqualTo((state.StartQuadrant + (clockwise ? 1 : -1) * steps[tick] + 4) % 4));
                var dir = new Vector2(MathF.Sin(q * MathF.PI / 2), -MathF.Cos(q * MathF.PI / 2));
                var neWave = (tick % 2 == 0) == state.NeSwFirst;
                var reverse = neWave ? state.NeSwReversed : state.NwSeReversed;
                var normal = Vector2.Normalize(new Vector2(neWave ? 1 : -1, -1));
                var near = (reverse != (tick >= 2) ? -5 : 5);
                var distance = Vector2.Dot(dir * 4, normal);
                Assert.That(MathF.Min(MathF.Abs(distance - near), MathF.Abs(distance + 3 * near)),
                    Is.GreaterThan(5 + 1.2f), $"tick={tick}, ne={ne}, nw={nw}, cw={clockwise}");
            }
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ForcedFloodSurvivesFourWaves(bool clockwise)
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P5FloodRotation = clockwise ? TriChoice.A : TriChoice.B;
            var positions = new List<Vector3>();
            var result = ExecuteUmadStage(5, 501, 31f, (game, elapsed) =>
            {
                var waveTime = UmadP5FullScenario.FloodBaseSec + UmadP5FloodScenario.FirstTelegraphAt
                    + UmadP5FloodScenario.ResolveDelayAfterTelegraph + positions.Count * UmadP5FloodScenario.TelegraphStagger;
                if (positions.Count == 4 || elapsed < waveTime - 0.08f) return;
                var members = game.World.Party.ActiveMembers().ToList();
                Assert.That(members, Has.Count.EqualTo(8));
                var center = members.Aggregate(Vector3.Zero, (sum, m) => sum + m.Position) / members.Count;
                Assert.That(members.Max(m => Vector3.Distance(m.Position, center)), Is.LessThan(1.6f));
                positions.Add(center);
            });
            Assert.That(result.Passed, Is.True, result.Summary);
            Assert.That(positions, Has.Count.EqualTo(4));
            var start = positions[0];
            var next = new Vector3(-start.Z, 0, start.X) * (clockwise ? 1 : -1);
            Assert.That(start.Length(), Is.EqualTo(4f).Within(0.3f));
            Assert.That(Vector3.Distance(positions[1], next), Is.LessThan(0.4f));
            Assert.That(Vector3.Distance(positions[2], -start), Is.LessThan(0.4f));
            Assert.That(Vector3.Distance(positions[3], -start), Is.LessThan(0.4f));
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void SmartRetryPreservesEncounterRandomStream(int stage)
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.SmartRotation;
            for (int seed = 301; seed <= 303; seed++)
            {
                int? next = null;
                void Sample(Game g, float _) => next ??= g.World.Rng.Next(int.MaxValue);
                director.LockedSeed = null;
                Assert.That(ExecuteUmadStage(stage, seed, 0.2f, Sample).Passed, Is.True);
                var original = (director.LastPullSummary, next);
                Assert.That(next, Is.Not.Null);
                director.LockedSeed = seed;
                next = null;
                Assert.That(ExecuteUmadStage(stage, seed, 0.2f, Sample).Passed, Is.True);
                Assert.That((director.LastPullSummary, next), Is.EqualTo(original));
            }
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ManualAssignmentsStayPrivateAcrossCoachChatAndDesktop(bool watch)
    {
        var checkedLesson = false;
        var result = ExecuteUmadStage(1, 801, 2f, (game, _) =>
        {
            if (checkedLesson) return;
            var teaching = game.World.Teaching;
            DebugBotControl.Enabled = false;
            teaching.Mode = watch ? TeachingMode.WatchCue : TeachingMode.ReviewOnly;
            teaching.BriefEnabled = true;
            teaching.ExplainRich(0, 5, "Hidden title", "Hidden roll", "Hidden rule", _ => "Hidden answer",
                watchGuide: new TeachingWatchGuide("Look", "Rule"));
            Assert.That(teaching.HideLiveAssignments, Is.True);
            Assert.That(teaching.Read(), Is.Null);
            Assert.That(teaching.ReadCues().items.Any(x => x.title == "Hidden title"), Is.False);
            var briefs = new List<string>();
            teaching.DrainBriefings((_, _, title, text) => briefs.Add(title + text(game.World.Party.PlayerRole)));
            Assert.That(briefs.Any(b => b.Contains("Hidden")), Is.False);
            Assert.That(briefs.Any(b => b.Contains("Look Rule")), Is.EqualTo(watch));
            DebugBotControl.Enabled = true;
            Assert.That(teaching.HideLiveAssignments, Is.False);
            Assert.That(teaching.ReadCues().items.Any(x => x.title == "Hidden title"), Is.True);
            checkedLesson = true;
        }, enableTeaching: true);
        Assert.That(result.Passed && checkedLesson, Is.True, result.Summary);
    }

    [Test]
    public void UmadGodModeKeepsEssentialKnockbacksAndCarries()
    {
        Assert.Multiple(() =>
        {
            Assert.That(UmadActions.DoubleTroubleTrapStack.KeepPracticeKnockback, Is.True);
            Assert.That(UmadActions.SharedTrap.KeepPracticeKnockback, Is.True);
            Assert.That(UmadActions.HeartlessArchangelStorm.KeepPracticeKnockback, Is.True);
            Assert.That(UmadActions.VacuumWave.KeepPracticeKnockback, Is.True);
        });

        var director = UmadPracticeDirector.Active;
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = BlackMageJobId;
        fake.BattleCharas.Player.Level = 100;
        var game = new Game();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.World.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        DebugBotControl.Enabled = false;
        PerRole.ForceSeats = true;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P1Gi1Tether = TriChoice.A;

            game.ZoneIn(UmadZone.Instance, SessionMode.Local);
            fake.Frame(0.04f, game.Tick);
            var party = NpcControlService.For(game).CreateEncounterParty();
            game.StartScenario(new RunScenarioParams(new UmadRun(1), party, 0, UmadControlDuty.Waymark, 6101));
            game.World.Numbers = null;
            game.GodMode = true;
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);

            var player = game.World.Party.Player!;
            var start = player.Position;
            player.CarryTo(start + new Vector3(0, 0, 5f));
            fake.Frame(1f / 30f, game.Tick);
            Assert.That(player.Position, Is.EqualTo(start), "Default CarryTo remains blocked under GodMode.");

            player.CarryTo(new Vector3(0f, 0f, -5f), keepInPractice: true);
            for (var i = 0; i < 40; i++) fake.Frame(1f / 30f, game.Tick);
            Assert.That(Vector3.Distance(player.Position, new Vector3(0f, 0f, -5f)), Is.LessThan(0.5f),
                "CarryTo(keepInPractice: true) should move a protected player.");

            // Advance to P1 Gi1 Wave Bullet tether knockback (~36.85s) with player standing south of UpperStatue (0, -10).
            while (game.World.Events.Elapsed < 36.2f)
            {
                if (game.World.Numbers is not null) game.World.Numbers = null;
                fake.Frame(1f / 30f, game.Tick);
            }
            var beforeKb = player.Position;
            while (game.World.Events.Elapsed < 38.2f)
            {
                if (game.World.Numbers is not null) game.World.Numbers = null;
                fake.Frame(1f / 30f, game.Tick);
            }
            Assert.That(player.Position.Z - beforeKb.Z, Is.GreaterThan(5f),
                $"Expected P1 Gi1 tether knockback to carry protected player south from {beforeKb}, ended at {player.Position}");
        }
        finally
        {
            PerRole.ForceSeats = false;
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
            game.Dispose();
        }
    }

    [Test]
    public void UmadEntranceFloorAndTeachingPauseTimelineWork()
    {
        // Pre-pull floor override prevents multi-phase z-fighting on zone-in.
        Assert.That(UmadZone.Instance.EntrancePhase, Is.Not.Null);
        Assert.That(UmadZone.Instance.EntrancePhase!.ArenaMapEffectOverrides[0x00], Is.EqualTo((ushort)0x10));

        var fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = BlackMageJobId;
        fake.BattleCharas.Player.Level = 100;
        var game = new Game();
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.World.Events.Elapsed));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DalamudServices.Install(nameof(Plugin.Game), game);
        DebugBotControl.Enabled = false;
        PerRole.ForceSeats = true;
        try
        {
            game.ZoneIn(UmadZone.Instance, SessionMode.Local);
            fake.Frame(0.04f, game.Tick);
            Assert.That(game.ZoneReady, Is.True);

            var teaching = game.World.Teaching;
            teaching.Enabled = true;
            teaching.PauseOnMistake = true;
            teaching.StepPause = true;

            var party = NpcControlService.For(game).CreateEncounterParty();
            game.StartScenario(new RunScenarioParams(new UmadRun(1), party, 0, UmadControlDuty.Waymark, 6101));
            game.World.Numbers = null;
            game.GodMode = true;
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);

            // Advance into P1 first lesson (>0.5s) -> StepPause triggers once for this Lesson.Id.
            for (var i = 0; i < 30 && !game.TeachingPaused; i++)
            {
                fake.Frame(1f / 30f, game.Tick);
                teaching.CheckAutoStepPause(game);
            }
            Assert.Multiple(() =>
            {
                Assert.That(game.TeachingPaused, Is.True);
                Assert.That(game.Paused, Is.True);
                Assert.That(teaching.ActiveFreeze?.Kind, Is.EqualTo(TeachingFreezeKind.NewMechanic));
            });

            var frozenTime = game.World.Events.Elapsed;
            fake.Frame(0.5f, game.Tick);
            Assert.That(game.World.Events.Elapsed, Is.EqualTo(frozenTime), "Combat clock must stay frozen during TeachingPaused.");

            teaching.ResumeFromFreeze(game);
            Assert.That(game.TeachingPaused, Is.False);
            teaching.CheckAutoStepPause(game);
            Assert.That(game.TeachingPaused, Is.False, "Same Lesson.Id must not re-trigger StepPause.");
            teaching.StepPause = false;

            // Record mistake -> auto-pauses with position & expected point; duplicate within 1.8s is deduped.
            var playerRole = game.World.Party.PlayerRole;
            teaching.Point(playerRole, new Vector3(10f, 0f, 10f), until: frozenTime + 10f, label: "测试安全点");
            teaching.RecordMistake(playerRole, "测试吃机制", preventedByGodMode: true);
            teaching.RecordMistake(playerRole, "测试吃机制", preventedByGodMode: true);
            Assert.Multiple(() =>
            {
                Assert.That(game.TeachingPaused, Is.True);
                Assert.That(teaching.ActiveFreeze?.Kind, Is.EqualTo(TeachingFreezeKind.Mistake));
                Assert.That(teaching.Mistakes.Count, Is.EqualTo(1));
                Assert.That(teaching.Mistakes[0].HasExpectedPos, Is.True);
                Assert.That(teaching.Mistakes[0].DistanceError, Is.GreaterThan(1f));
            });

            teaching.ResumeFromFreeze(game);
            // Starting a new run preserves previous pull's mistakes for pre-pull review.
            teaching.BeginRun();
            Assert.Multiple(() =>
            {
                Assert.That(teaching.Mistakes.Count, Is.EqualTo(0));
                Assert.That(teaching.PreviousRunMistakes.Count, Is.EqualTo(1));
            });

            // BuildHeadline keeps short badges and strips verbose seat prefixes.
            Assert.That(MechanicTeaching.BuildHeadline("测试", "[假] 假分摊 → 分散！", "长说明", null, null),
                Is.EqualTo("[假] 假分摊 → 分散！"));
            Assert.That(MechanicTeaching.BuildHeadline("死刑", null, "你是H2：站在BOSS正南身后输出，别去正面。", null, null),
                Is.EqualTo("站在BOSS正南身后输出，别去正面"));
            Assert.That(MechanicTeaching.BuildHeadline("死刑", null, "你是H2：站在BOSS正南身后输出与治疗，绝不要走到BOSS正面吃120°扇形死刑。", null, null),
                Is.EqualTo("站在BOSS正南身后输出与治疗"));

            // Enrage failure must not inherit the currently active movement lesson's title or instruction.
            teaching.RecordFailure("绝妖星 P3 双神狂暴。");
            Assert.That(teaching.Mistakes[^1].LessonTitle, Is.EqualTo("阶段输出检测（狂暴）"));
            Assert.That(teaching.Mistakes[^1].ExpectedAction, Does.Contain("输出"));
        }
        finally
        {
            PerRole.ForceSeats = false;
            game.Dispose();
        }
    }

    [Test]
    public void P1TrapKeepsTheSeededMemberOnlyWhenEligible()
    {
        Assert.That(UmadP1FullScenario.SelectTrapRecipient(MainTank, _ => true), Is.EqualTo(MainTank));
        Assert.That(UmadP1FullScenario.SelectTrapRecipient(MainTank, r => r == ShieldHealer || r == MeleeDpsA),
            Is.EqualTo(ShieldHealer));
        Assert.That(UmadP1FullScenario.SelectTrapRecipient(MainTank, r => r == MeleeDpsA), Is.Null);
    }

    [Test]
    public void P1TrapCannotContaminateADeadTanksRevival()
    {
        var director = UmadPracticeDirector.Active;
        var killed = false;
        var observed = false;
        var poisonedCorpse = false;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P1Gi1Trap1 = TriChoice.A;
            var (_, summary) = ExecuteUmadStage(1, 101, 51, (game, now) =>
            {
                if (game.ActiveScenario is not UmadRun { ClockReady: true } run || now - run.StageStart < 45f) return;
                var target = game.Player!;
                if (!killed) killed = game.Kill(target, "pre-trap death", requiredSacrifice: true);
                if (!killed) return;
                poisonedCorpse |= target.HasStatus(StatusId.DoubleTroubleTrap);
                observed |= target.Dead && game.World.Party.AllMembers().Any(m =>
                    m.IsAlive() && m is ISimPartyMember pm && pm.Role is MainTank or OffTank or RegenHealer or ShieldHealer &&
                    m.HasStatus(StatusId.DoubleTroubleTrap));
            }, jobId: 19);
            Assert.That(killed && observed, Is.True, summary);
            Assert.That(poisonedCorpse, Is.False, summary);
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [TestCase(101)]
    [TestCase(102)]
    [TestCase(103)]
    [TestCase(104)]
    [TestCase(105)]
    public void P1FullBirdPfSurvivesAllMechanics(int seed)
        => AssertStageSurvives(stage: 1, seed: seed, stopAt: 196f);

    [TestCase(101, true)]
    [TestCase(102, false)]
    [TestCase(103, true)]
    [TestCase(104, false)]
    public void P1FullBirdPfAiPassesUnderGodModeAcrossConfusedAndSleepSeeds(int seed, bool forceConfused)
    {
        var director = UmadPracticeDirector.Active;
        try
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P1Gi3Will = forceConfused ? TriChoice.A : TriChoice.B;
            // SGE (40) puts player in H2 seat (Support); tests both Confused and Sleep under GodMode=true.
            var (passed, summary) = ExecuteUmadStage(stage: 1, seed: seed, stopAt: 196f, godMode: true, jobId: 40);
            Assert.That(passed, Is.True, $"P1 GodMode AI failed (forceConfused={forceConfused}): {summary}");
        }
        finally
        {
            director.ResetAll();
            director.Mode = UmadPracticeSelectionMode.Random;
        }
    }

    [TestCase(260, -9.25f, 0f, -13.8f, -13.6f, 12.4f, -6.5f)]
    [TestCase(69, -6.35f, -7.04f, -13.89f, -12.05f, 10.91f, 9.28f)]
    [TestCase(152, -4.62f, -7f, .57f, -18.62f, 12.45f, -6.51f)]
    [TestCase(39, 2.95f, -7.56f, -.07f, -18.44f, -13.41f, 4.48f)]
    public void TrineDrillReachesBirdPositionsBeforeDoubleWings(int seed,
        float mx, float mz, float sx, float sz, float px, float pz)
    {
        var director = UmadPracticeDirector.Active;
        director.ResetAll();
        try
        {
            director.SetSelectedSlice(2, 2);
            var sampled = false;
            var (passed, summary) = ExecuteUmadStage(2, seed, 25.5f, (game, elapsed) =>
            {
                if (sampled || elapsed < 24.35f) return;
                sampled = true;
                var teaching = game.World.Teaching;
                teaching.Mode = TeachingMode.FullGuide;
                var cue = teaching.ReadOverlay(inCombat: true)!;
                Assert.That(cue.Title, Does.Contain("双翼"));
                Assert.That(cue.Callouts.Count, Is.EqualTo(3));
                foreach (var role in Enum.GetValues<PartyRole>())
                {
                    var actual = game.World.Party.Get(role)!.Position;
                    var (x, z, label) = role switch
                    {
                        MainTank => (mx, mz, "MT 近"),
                        OffTank => (sx, sz, "ST 远"),
                        _ => (px, pz, "六人内一环")
                    };
                    var marker = cue.Callouts.Single(c => c.Label == label);
                    Assert.That(Vector3.Distance(actual, new(x, 0, z)), Is.LessThan(role == MainTank ? 2f : 3.5f),
                        $"{role} actual={actual}");
                    Assert.That(Vector3.Distance(actual, marker.Position), Is.LessThan(.45f), role.ToString());
                    Assert.That(cue.Visuals.OfType<TeachingVisual.Circle>().Any(c => c.Label == label && c.Center == marker.Position), Is.True);
                }
            }, enableTeaching: true);
            Assert.That(passed && sampled, Is.True, summary);
        }
        finally
        {
            director.ResetAll();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ForsakenSeventhTowerUsesSixthSoakForManualH2AndAiSt(bool missLeft)
    {
        var director = UmadPracticeDirector.Active;
        director.ResetAll();
        try
        {
            director.SetSelectedSlice(2, 1);
            var misses = new List<(PartyRole Role, Vector2? Spot)>();
            float[] impacts = [24.16f, 34.17f, 45.21f, 55.22f, 66.26f, 76.27f, 87.31f, 97.32f];
            var round = 0;
            var attached = false;
            var (passed, summary) = ExecuteUmadStage(2, 724100, missLeft ? 87.6f : 98.4f, (game, now) =>
            {
                var party = game.World.Party;
                if (!attached)
                {
                    Assert.That(party.PlayerRole, Is.EqualTo(ShieldHealer));
                    ((UmadRun)game.ActiveScenario!).Penalty += (role, _, cause, spot) =>
                    {
                        if (cause.Contains("双人塔")) misses.Add((role, spot));
                    };
                    attached = true;
                }
                if (now is >= 81f and < 88.1f)
                {
                    DebugBotControl.Enabled = false;
                    if (now > 84f) game.Player!.SetPosition(missLeft ? Vector3.Zero : new Vector3(-4.732f, 0, -6.465f));
                }
                else if (now >= 88.1f) DebugBotControl.Enabled = true;
                if (round == 8 || now < impacts[round] - .10f) return;
                var axis = Direction.All[round];
                var left = axis.Apply(new Vector3(5.657f, 0, -5.657f));
                var right = axis.Apply(new Vector3(-5.657f, 0, -5.657f));
                var seats = Enum.GetValues<PartyRole>();
                PartyRole[] At(Vector3 center) => seats.Where(r =>
                    Vector3.Distance(party.Get(r)!.Position, center) < 4f).ToArray();
                if (round == 0)
                {
                    Assert.That(At(left), Is.EquivalentTo(new[] { MainTank, RegenHealer }));
                    Assert.That(At(right), Is.EquivalentTo(new[] { MeleeDpsA, PhysRangedDps }));
                }
                if (round == 2)
                {
                    Assert.That(At(left), Is.EquivalentTo(new[] { MeleeDpsA, MainTank }));
                    Assert.That(At(right), Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps }));
                }
                if (round is 4 or 5)
                {
                    Assert.That(At(left), Is.EquivalentTo(new[] { ShieldHealer, MeleeDpsB }));
                    Assert.That(At(right), Is.EquivalentTo(new[] { OffTank, CasterDps }));
                }
                if (round == 6)
                {
                    Assert.That(At(right), Is.EquivalentTo(new[] { OffTank, CasterDps }), "ST must stay right");
                    Assert.That(At(left), Is.EquivalentTo(missLeft ? new[] { MeleeDpsB } : new[] { ShieldHealer, MeleeDpsB }));
                }
                if (!missLeft || round != 6)
                {
                    Assert.That(At(left), Has.Length.EqualTo(2), $"left {round + 1}");
                    Assert.That(At(right), Has.Length.EqualTo(2), $"right {round + 1}");
                    Assert.That(At(left).Concat(At(right)), Is.EquivalentTo(round is < 3 or 7
                        ? new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }
                        : new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }));
                }
                round++;
            }, jobId: 40);
            Assert.That(round, Is.EqualTo(missLeft ? 7 : 8), summary);
            if (missLeft)
            {
                Assert.That(misses, Has.Count.EqualTo(1), summary);
                Assert.That(misses[0].Role, Is.EqualTo(ShieldHealer));
                Assert.That(Vector2.Distance(misses[0].Spot!.Value, new(-4.732f, -6.465f)), Is.LessThan(1f));
            }
            else
            {
                Assert.That(passed, Is.True, summary);
                Assert.That(misses, Is.Empty);
            }
        }
        finally { director.ResetAll(); }
    }

    [TestCase(97737, ShieldHealer, MeleeDpsB, -10.96f, -2.19f, -11.74f, 0f)]
    [TestCase(42805, OffTank, CasterDps, -3.25f, 8.49f, 3.32f, 9.12f)]
    public void ForsakenSameTowerUsesActualLeftAtImpact(int seed, PartyRole first, PartyRole second,
        float lx, float lz, float rx, float rz)
    {
        var director = UmadPracticeDirector.Active;
        director.ResetAll();
        try
        {
            director.SetSelectedSlice(2, 1);
            var checkedPair = false;
            var (_, summary) = ExecuteUmadStage(2, seed, 87.3f, (game, now) =>
            {
                var a = game.World.Party.Get(first)!;
                var b = game.World.Party.Get(second)!;
                if (now is >= 76f and < 77f)
                {
                    a.SetPosition(new Vector3(rx, 0, rz));
                    b.SetPosition(new Vector3(lx, 0, lz));
                }
                if (now is >= 81.8f and < 82.35f)
                {
                    a.SetPosition(new Vector3(-8, 0, -1));
                    b.SetPosition(new Vector3(-8, 0, 1));
                }
                if (now < 87.2f || checkedPair) return;
                Assert.That(Vector3.Distance(b.Position, new(-5.2f, 0, -7.2f)), Is.LessThan(.5f), "left at impact");
                Assert.That(Vector3.Distance(a.Position, new(-3.5f, 0, 8.4f)), Is.LessThan(.5f), "right at impact");
                checkedPair = true;
            }, jobId: 40);
            Assert.That(checkedPair, Is.True, summary);
        }
        finally { director.ResetAll(); }
    }

    [TestCase(201)]
    [TestCase(202)]
    [TestCase(203)]
    [TestCase(204)]
    [TestCase(205)]
    public void P2FullBirdPfSurvivesAllMechanics(int seed)
        => AssertStageSurvives(stage: 2, seed: seed, stopAt: 171f);

    [TestCase(301)]
    [TestCase(302)]
    [TestCase(303)]
    [TestCase(304)]
    [TestCase(305)]
    public void P3FullBirdPfSurvivesAllMechanics(int seed)
        => AssertStageSurvives(stage: 3, seed: seed, stopAt: 296f);

    [TestCase(401)]
    [TestCase(402)]
    [TestCase(403)]
    [TestCase(404)]
    [TestCase(405)]
    public void P4FullBirdPfSurvivesAllMechanics(int seed)
        => AssertStageSurvives(stage: 4, seed: seed, stopAt: 125f);

    [TestCase(501)]
    [TestCase(502)]
    [TestCase(503)]
    [TestCase(504)]
    [TestCase(505)]
    public void P5FullBirdPfSurvivesAllMechanics(int seed)
        => AssertStageSurvives(stage: 5, seed: seed, stopAt: 193f);

    [TestCase(1, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 1)]
    [TestCase(2, 2)]
    public void IceSpreadAfterPushUsesAssignedQuadrants(int ice, int tether)
    {
        var plan = new UmadAssignments { Mode = UmadPracticeSelectionMode.Manual };
        plan.Set(UmadPick.Fire, ShieldHealer, 2);
        plan.Set(UmadPick.IceSafe, ShieldHealer, ice);
        plan.Set(UmadPick.Tether, ShieldHealer, tether);
        var sampled = false;
        var (passed, summary) = ExecuteUmadStage(1, 105, 40.3f, (game, elapsed) =>
        {
            if (sampled || elapsed < 39.30f) return;
            sampled = true;
            var spots = Enum.GetValues<PartyRole>().Select(r => game.World.Party.Get(r)!.Position).ToArray();
            for (int i = 0; i < 8; i++)
            {
                var spot = spots[i];
                Assert.That(Math.Sign(spot.X), Is.EqualTo(i < 4 ? -1 : 1), $"slot {i}: {spot}");
                Assert.That(Math.Sign(spot.Z), Is.EqualTo((ice == 1) == (i < 4) ? -1 : 1), $"slot {i}: {spot}");
                if (i % 4 >= 2) Assert.That(spot.Length(), Is.GreaterThan(10f), $"outer slot {i}: {spot}");
                for (int j = 0; j < i; j++)
                    Assert.That(Vector3.Distance(spot, spots[j]), Is.GreaterThan(5f), $"slots {i}, {j}: {spot}, {spots[j]}");
            }
        }, soloPicks: plan.Encode());
        Assert.That(passed && sampled, Is.True, summary);
    }

    private static void AssertStageSurvives(int stage, int seed, float stopAt)
    {
        var (passed, summary) = ExecuteUmadStage(stage, seed, stopAt);
        Assert.That(passed, Is.True, $"P{stage} failed: {summary}");
    }

    private static (bool Passed, string Summary) ExecuteUmadStage(
        int stage,
        int seed,
        float stopAt,
        Action<Game, float>? probe = null,
        bool godMode = false,
        byte jobId = BlackMageJobId,
        bool enableTeaching = false,
        string? soloPicks = null)
    {
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = jobId;
        fake.BattleCharas.Player.Level = 100;
        Game? game = null;
        var log = TraceLog.Create(() => game?.World.Events.Elapsed ?? 0f);
        DalamudServices.Install(nameof(Plugin.Log), log);
        var config = new Configuration();
        config.PracticeUi!.SoloPicks = soloPicks;
        DalamudServices.Install(nameof(Plugin.Config), config);
        DebugBotControl.Enabled = true;
        PerRole.ForceSeats = true;

        var deaths = new List<string>();
        var failures = new List<string>();
        var damageDowns = new List<string>();
        var seenDamageDown = new HashSet<PartyRole>();
        string? exception = null;
        var finalElapsed = 0f;

        game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        try
        {
            game.PartyMemberKilled += (r, cause, actionId, statusId) =>
                deaths.Add($"{r} died at t={game.World.Events.Elapsed:F2}: {cause} (action={actionId}, status={statusId})");
            game.MechanicFailed += reason =>
                failures.Add($"mechanic failed at t={game.World.Events.Elapsed:F2}: {reason}");

            game.ZoneIn(UmadZone.Instance, SessionMode.Local);
            fake.Frame(0.04f, game.Tick);
            if (enableTeaching)
            {
                game.World.Teaching.Enabled = true;
                game.World.Teaching.PauseOnMistake = false;
                game.World.Teaching.StepPause = false;
                game.World.Teaching.ShowVisualSandbox = true;
                game.World.Teaching.ShowPartyGhosts = true;
            }

            var run = new UmadRun(stage);
            var party = NpcControlService.For(game).CreateEncounterParty();
            game.StartScenario(new RunScenarioParams(run, party, 0, UmadControlDuty.Waymark, seed));
            if (godMode) game.GodMode = true;
            // Disable Lv.100 HP-budget raidwide tuning in headless geometry/mechanic tests
            // (matches standalone scenario tests: geometry failures, VulnUp double-hits, stack headcounts,
            // towers, puddles, arrows, gazes, and tethers remain fully lethal).
            game.World.Numbers = null;
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);

            if (game.Status < SessionStatus.Running)
                exception = "did not start";

            const float dt = 1f / 30f;
            var p3Shift = stage == 3 && enableTeaching ? UmadPracticeDirector.Active.GetSelectedSliceSpec(3).ShiftSeconds : 0f;
            var nextAccretionHeal = MathF.Max(1.0f, 142.2f - p3Shift);
            var frameBudget = (int)((stopAt + 10f) / dt) + 300;
            while (exception is null
                   && frameBudget-- > 0
                   && game.LastRun is not { Paused: true }
                   && game.Status is not (SessionStatus.Succeeded or SessionStatus.CompletedFailed or SessionStatus.Frozen)
                   && game.World.Events.Elapsed < stopAt)
            {
                // Keep routine chip HP topped up in headless runs without combat bots,
                // while preserving Lethal / VulnUp / Stack-shortage kills and DamageDown detection.
                if (game.World.Numbers is not null) game.World.Numbers = null;
                var now = game.World.Events.Elapsed;
                var inP3AccretionWindow = stage == 3 && (now + p3Shift) is >= 134f and < 154f;
                var anyEarthResDown = false;
                SimCharacter? accretionTarget = null;
                foreach (var m in game.World.Party.ActiveMembers())
                {
                    if (!m.IsAlive()) continue;
                    if (m is ISimPartyMember pm && m.HasStatus(StatusId.DamageDown) && seenDamageDown.Add(pm.Role))
                        damageDowns.Add($"{pm.Role} received DamageDown at t={now:F2}");
                    if (m.HasStatus(StatusId.EarthResistanceDownII)) anyEarthResDown = true;
                    if (m.HasStatus(StatusId.Accretion))
                    {
                        accretionTarget ??= m;
                        continue;
                    }
                    if (!inP3AccretionWindow && m.Health < m.MaxHealth)
                        m.ApplyHealing(m.MaxHealth - m.Health);
                }
                if (inP3AccretionWindow && accretionTarget is not null && !anyEarthResDown && now >= nextAccretionHeal)
                {
                    if (accretionTarget.Health < accretionTarget.MaxHealth)
                        accretionTarget.ApplyHealing(accretionTarget.MaxHealth - accretionTarget.Health);
                    nextAccretionHeal = now + 4.5f;
                }
                fake.Frame(dt, game.Tick);
                probe?.Invoke(game, game.World.Events.Elapsed);
            }
            finalElapsed = game.World.Events.Elapsed;
        }
        catch (Exception ex)
        {
            finalElapsed = game.World.Events.Elapsed;
            exception = $"threw at t={finalElapsed:F2}: {ex}";
        }
        finally
        {
            DebugBotControl.Enabled = false;
            PerRole.ForceSeats = false;
            game.Dispose();
        }

        var passed = exception is null && deaths.Count == 0 && failures.Count == 0 && damageDowns.Count == 0;
        var lines = new List<string> { $"P{stage} seed={seed} (elapsed={finalElapsed:F1}s):" };
        if (exception is not null) lines.Add($"  {exception}");
        lines.AddRange(deaths.Select(d => $"  {d}"));
        lines.AddRange(failures.Select(f => $"  {f}"));
        lines.AddRange(damageDowns.Select(d => $"  {d}"));
        return (passed, string.Join(Environment.NewLine, lines));
    }

    [TestCase(1, 101)] // Gi1Wave1
    [TestCase(2, 102)] // Gi1Wave2
    [TestCase(3, 103)] // Gi2All
    [TestCase(4, 104)] // Gi3All
    public void P1DrillSliceCompletesCleanlyAndEmits3DVisuals(int sliceIndex, int seed)
    {
        var slice = (UmadP1DrillSlice)sliceIndex;
        var director = UmadPracticeDirector.Active;
        var spec = UmadPracticeDirector.GetP1SliceSpec(slice);
        var sawTypes = new HashSet<Type>();
        var sawGhosts = false;
        var drillSettled = false;

        try
        {
            director.ResetAll();
            director.P1DrillSlice = slice;
            director.AutoLoopP1Drill = false;

            // Force player-visible interactive branches so KnockbackPreview / Rock / Tower / Arrow visuals are exercised.
            director.Mode = UmadPracticeSelectionMode.Manual;
            director.Manual.P1Gi1Tether = TriChoice.A;
            director.Manual.P1Gi1Laser = TriChoice.B;
            director.Manual.P1Gi1Trap1 = TriChoice.B;
            director.Manual.P1Gi2Role = TriChoice.B; // R1 rock -> R2 gravity
            director.Manual.P1Gi3Will = TriChoice.A; // Confused

            var stopAt = (spec.EndFightTime - spec.ShiftSeconds) + 2.0f;
            var (passed, summary) = ExecuteUmadStage(
                stage: 1,
                seed: seed,
                stopAt: stopAt,
                enableTeaching: true,
                probe: (game, _) =>
                {
                    if (!drillSettled && game.ActiveScenario is UmadRun { DrillCompleted: true } run)
                    {
                        Assert.That(run.Cleared, Is.False);
                        Assert.That(GameRuntimeControlAdapter.DutyComplete(run, SessionStatus.Succeeded), Is.False);
                        Assert.That(game.CaptureLastRun()?.outcome, Is.EqualTo("drill"));
                        drillSettled = true;
                    }
                    game.World.Teaching.Mode = TeachingMode.FullGuide;
                    var snap = game.World.Teaching.ReadOverlay(inCombat: true);
                    if (snap?.Visuals is { Count: > 0 })
                    {
                        foreach (var v in snap.Visuals)
                        {
                            sawTypes.Add(v.GetType());
                            if (v is TeachingVisual.PartyGhost) sawGhosts = true;
                        }
                    }
                });

            Assert.That(passed, Is.True, $"Slice {slice} failed:\n{summary}");
            Assert.That(drillSettled, Is.True);
            Assert.That(sawGhosts, Is.True, $"Slice {slice} should emit 8-player PartyGhost visuals");

            switch (slice)
            {
                case UmadP1DrillSlice.Gi1Wave1:
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Cone)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.KnockbackPreview)));
                    break;
                case UmadP1DrillSlice.Gi1Wave2:
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Circle)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.LinkLine)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.KnockbackPreview)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Rect)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Cone)));
                    break;
                case UmadP1DrillSlice.Gi2All:
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Cone)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Circle)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.LinkLine)));
                    break;
                case UmadP1DrillSlice.Gi3All:
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Arrow)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.LinkLine)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Rect)));
                    Assert.That(sawTypes, Does.Contain(typeof(TeachingVisual.Circle)));
                    break;
            }
        }
        finally
        {
            director.ResetAll();
        }
    }

    [Test]
    public void P1ManualModesEmitZeroLiveDrawingsAndSpoilerFreeWatchCues()
    {
        var director = UmadPracticeDirector.Active;
        Dictionary<string, string> RunAndCollect(bool branchA)
        {
            var cues = new Dictionary<string, string>();
            var sawPostMortemVisuals = false;
            var fake = FakeGame.Install();
            fake.BattleCharas.Player.ClassJob = BlackMageJobId;
            fake.BattleCharas.Player.Level = 100;
            var game = new Game();
            DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.World.Events.Elapsed));
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            DalamudServices.Install(nameof(Plugin.Game), game);
            DebugBotControl.Enabled = false;
            PerRole.ForceSeats = true;
            try
            {
                director.ResetAll();
                director.Mode = UmadPracticeSelectionMode.Manual;
                director.Manual.P1Gi1Tether = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi1Fire = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi1Laser = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi1Trap1 = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi2Role = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi3Arrows = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi3Will = branchA ? TriChoice.A : TriChoice.B;
                director.Manual.P1Gi3Gaze = branchA ? TriChoice.A : TriChoice.B;

                game.ZoneIn(UmadZone.Instance, SessionMode.Local);
                fake.Frame(0.04f, game.Tick);
                var teaching = game.World.Teaching;
                Assert.That(teaching.Mode, Is.EqualTo(TeachingMode.ReviewOnly), "Default mode must be pure manual (ReviewOnly).");
                teaching.Enabled = true;
                teaching.PauseOnMistake = true;

                var party = NpcControlService.For(game).CreateEncounterParty();
                game.StartScenario(new RunScenarioParams(new UmadRun(1), party, 0, UmadControlDuty.Waymark, branchA ? 801 : 802));
                game.World.Numbers = null;
                game.GodMode = true;
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);

                // Sample across the whole P1 timeline (with GodMode + manual player)
                for (var step = 0; step < 390 && game.World.Events.Elapsed < 192f; step++)
                {
                    if (game.TeachingPaused) teaching.ResumeFromFreeze(game);
                    if (game.World.Numbers is not null) game.World.Numbers = null;
                    fake.Frame(0.5f, game.Tick);
                    if (game.TeachingPaused)
                    {
                        if (teaching.ActiveFreeze?.Visuals is { Count: > 0 }) sawPostMortemVisuals = true;
                        teaching.ResumeFromFreeze(game);
                    }

                    // 1. Pure manual mode: ZERO live visuals, ZERO points, ZERO facing, ZERO callouts, ZERO headline, ZERO cue.
                    teaching.Mode = TeachingMode.ReviewOnly;
                    var pure = teaching.ReadOverlay(inCombat: true);
                    if (pure != null && !pure.PrePull)
                    {
                        Assert.That(pure.Visuals, Is.Empty, $"ReviewOnly leaked visuals at {pure.Title}");
                        Assert.That(pure.HasPoint, Is.False, $"ReviewOnly leaked target point at {pure.Title}");
                        Assert.That(pure.Facing, Is.Null, $"ReviewOnly leaked facing arrow at {pure.Title}");
                        Assert.That(pure.Callouts, Is.Empty, $"ReviewOnly leaked callouts at {pure.Title}");
                        Assert.That(pure.Headline, Is.Empty, $"ReviewOnly leaked headline at {pure.Title}");
                        Assert.That(pure.WatchCue, Is.Empty, $"ReviewOnly leaked watch cue at {pure.Title}");
                    }

                    // 2. WatchCue mode: still ZERO live visuals/points/facing/callouts/headline, ONLY pull-invariant WatchCue.
                    teaching.Mode = TeachingMode.WatchCue;
                    var cue = teaching.ReadOverlay(inCombat: true);
                    if (cue != null && !cue.PrePull && !string.IsNullOrEmpty(cue.WatchCue))
                    {
                        Assert.That(cue.Visuals, Is.Empty, $"WatchCue leaked visuals at {cue.Title}");
                        Assert.That(cue.HasPoint, Is.False, $"WatchCue leaked target point at {cue.Title}");
                        Assert.That(cue.Facing, Is.Null, $"WatchCue leaked facing arrow at {cue.Title}");
                        Assert.That(cue.Callouts, Is.Empty, $"WatchCue leaked callouts at {cue.Title}");
                        Assert.That(cue.Headline, Is.Empty, $"WatchCue leaked headline at {cue.Title}");
                        cues[cue.Title] = cue.WatchCue;
                    }

                    // 3. Verify post-mortem freeze DOES attach 3D visuals once a mistake occurs, then disappears on resume.
                    if (!sawPostMortemVisuals && game.World.Events.Elapsed is > 28f and < 35f)
                    {
                        teaching.Mode = TeachingMode.ReviewOnly;
                        teaching.RecordMistake(game.World.Party.PlayerRole, "测试踩错", preventedByGodMode: true);
                        Assert.That(game.TeachingPaused, Is.True);
                        Assert.That(teaching.ActiveFreeze?.Visuals, Is.Not.Null.And.Not.Empty, "Mistake freeze must retain 3D post-mortem anatomy");
                        sawPostMortemVisuals = true;
                        teaching.ResumeFromFreeze(game);
                        Assert.That(teaching.ReadOverlay(inCombat: true)?.Visuals, Is.Empty, "Visuals must vanish immediately on resume");
                    }
                }
                Assert.That(sawPostMortemVisuals, Is.True);
                return cues;
            }
            finally
            {
                PerRole.ForceSeats = false;
                director.ResetAll();
                game.Dispose();
            }
        }

        var cuesA = RunAndCollect(branchA: true);
        var cuesB = RunAndCollect(branchA: false);
        Assert.That(cuesA.Count, Is.GreaterThanOrEqualTo(18), $"Expected full P1 watch cues, got {cuesA.Count}");
        foreach (var (title, cueText) in cuesA)
        {
            Assert.That(cuesB.ContainsKey(title), Is.True, $"Missing lesson '{title}' in opposite branch run");
            Assert.That(cuesB[title], Is.EqualTo(cueText),
                $"WatchCue for '{title}' differed across opposite branch rolls — must never leak current pull answer!");
        }
    }

    [TestCase(2, 1, 201)] // P2 Forsaken 8 towers
    [TestCase(2, 2, 202)] // P2 Trine + Wings
    [TestCase(3, 1, 301)] // P3 Opener + Night
    [TestCase(3, 2, 302)] // P3 VacuumWave + LimitCut
    [TestCase(3, 3, 303)] // P3 BlackHole + NoCCHH
    [TestCase(4, 1, 401)] // P4 Triple Mystery
    [TestCase(4, 2, 402)] // P4 Flood + Elements + Gazes
    [TestCase(5, 1, 501)] // P5 Flood + Orchestra 1
    [TestCase(5, 2, 502)] // P5 Celestriad
    [TestCase(5, 3, 503)] // P5 Exaflares + Orchestra 2
    [TestCase(5, 4, 504)] // P5 Final Forsaken Null
    public void AllP2ToP5DrillSlicesCompleteCleanly(int stage, int sliceIndex, int seed)
    {
        var director = UmadPracticeDirector.Active;
        var spec = UmadPracticeDirector.GetSliceSpec(stage, sliceIndex);
        Assert.That(spec.IsFull, Is.False);
        var sawWatchGuide = false;

        try
        {
            director.ResetAll();
            director.SetSelectedSlice(stage, sliceIndex);
            director.AutoLoopDrill = false;

            var stopAt = (spec.EndFightTime - spec.ShiftSeconds) + 2.0f;
            var (passed, summary) = ExecuteUmadStage(
                stage: stage,
                seed: seed,
                stopAt: stopAt,
                enableTeaching: true,
                probe: (game, _) =>
                {
                    game.World.Teaching.Mode = TeachingMode.WatchCue;
                    var snap = game.World.Teaching.ReadOverlay(inCombat: true);
                    if (snap?.WatchGuide is { LookAt.Length: > 0, HowToSolve.Length: > 0 })
                        sawWatchGuide = true;
                });

            Assert.That(passed, Is.True, $"P{stage} slice #{sliceIndex} ({spec.ShortLabel}) failed:\n{summary}");
            Assert.That(sawWatchGuide, Is.True, $"P{stage} slice #{sliceIndex} ({spec.ShortLabel}) should emit WatchGuides");
        }
        finally
        {
            director.ResetAll();
        }
    }

    [TestCase(1, 192f, true, 18)]
    [TestCase(2, 168f, false, 10)]
    [TestCase(3, 294f, true, 16)]
    [TestCase(4, 124f, true, 10)]
    [TestCase(5, 190f, true, 12)]
    public void AllStagesManualWatchGuidesAreZeroCheatAndPullInvariant(
        int stage,
        float stopAt,
        bool expectWorldPointAnchor,
        int minLessons)
    {
        var director = UmadPracticeDirector.Active;
        string[] forbiddenGlyphs = ["⏸", "✕", "⚠", "🎬", "🧭", "🎯", "⚔", "📖", "🔁", "👁", "🔴", "🔵", "🔥", "💧", "⚡", "❄", "☠", "➡", "⬅", "★", "⚪", "⚫"];

        Dictionary<float, (string LookAt, string HowToSolve, WatchAnchorKind Kind, string? Tag)> Collect(bool branchA)
        {
            var map = new Dictionary<float, (string, string, WatchAnchorKind, string?)>();
            var sawSelfAnchor = false;
            var sawWorldAnchor = false;
            var fake = FakeGame.Install();
            fake.BattleCharas.Player.ClassJob = BlackMageJobId;
            fake.BattleCharas.Player.Level = 100;
            var game = new Game();
            DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game.World.Events.Elapsed));
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            DalamudServices.Install(nameof(Plugin.Game), game);
            DebugBotControl.Enabled = false;
            PerRole.ForceSeats = true;
            try
            {
                director.ResetAll();
                director.Mode = UmadPracticeSelectionMode.Manual;
                switch (stage)
                {
                    case 1:
                        director.Manual.P1Gi1Tether = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P1Gi1Fire = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P1Gi3Gaze = branchA ? TriChoice.A : TriChoice.B;
                        break;
                    case 2:
                        director.Manual.P2Group = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P2LastEnd = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P2FirstWing = branchA ? TriChoice.A : TriChoice.B;
                        break;
                    case 3:
                        director.Manual.P3Element = branchA ? P3PlayerElementOverride.Fire : P3PlayerElementOverride.Water;
                        director.Manual.P3Wind = branchA ? P3PlayerWindOverride.Headwind : P3PlayerWindOverride.Tailwind;
                        director.Manual.P3FirstSlap = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P3StompOrder = branchA ? TriChoice.A : TriChoice.B;
                        break;
                    case 4:
                        director.Manual.P4FloodDebuff = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P4FloodTruth = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P4Gaze1Truth = branchA ? TriChoice.A : TriChoice.B;
                        break;
                    case 5:
                        director.Manual.P5FloodRotation = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P5Orch1Holy = branchA ? TriChoice.A : TriChoice.B;
                        director.Manual.P5CelestriadSet1 = branchA ? TriChoice.A : TriChoice.B;
                        break;
                }

                game.ZoneIn(UmadZone.Instance, SessionMode.Local);
                fake.Frame(0.04f, game.Tick);
                var teaching = game.World.Teaching;
                teaching.Enabled = true;
                teaching.PauseOnMistake = false;

                var party = NpcControlService.For(game).CreateEncounterParty();
                game.StartScenario(new RunScenarioParams(new UmadRun(stage), party, 0, UmadControlDuty.Waymark, branchA ? 901 + stage : 951 + stage));
                game.World.Numbers = null;
                game.GodMode = true;
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);

                var steps = (int)(stopAt / 1.0f) + 2;
                for (var s = 0; s < steps && game.World.Events.Elapsed < stopAt; s++)
                {
                    if (game.World.Numbers is not null) game.World.Numbers = null;
                    fake.Frame(1.0f, game.Tick);

                    teaching.Mode = TeachingMode.ReviewOnly;
                    var pure = teaching.ReadOverlay(inCombat: true);
                    if (pure != null && !pure.PrePull)
                    {
                        Assert.That(pure.Visuals, Is.Empty, $"P{stage} ReviewOnly leaked visuals");
                        Assert.That(pure.HasPoint, Is.False, $"P{stage} ReviewOnly leaked point");
                        Assert.That(pure.Facing, Is.Null, $"P{stage} ReviewOnly leaked facing");
                        Assert.That(pure.Callouts, Is.Empty, $"P{stage} ReviewOnly leaked callouts");
                        Assert.That(pure.Headline, Is.Empty, $"P{stage} ReviewOnly leaked headline");
                        Assert.That(pure.WatchGuide, Is.Null, $"P{stage} ReviewOnly leaked WatchGuide");
                    }

                    teaching.Mode = TeachingMode.WatchCue;
                    var cue = teaching.ReadOverlay(inCombat: true);
                    if (cue != null && !cue.PrePull && cue.WatchGuide is { } wg)
                    {
                        Assert.That(cue.Visuals, Is.Empty, $"P{stage} WatchCue leaked visuals");
                        Assert.That(cue.HasPoint, Is.False, $"P{stage} WatchCue leaked point");
                        Assert.That(cue.Facing, Is.Null, $"P{stage} WatchCue leaked facing");
                        Assert.That(cue.Callouts, Is.Empty, $"P{stage} WatchCue leaked callouts");
                        Assert.That(cue.Headline, Is.Empty, $"P{stage} WatchCue leaked headline");
                        Assert.That(wg.LookAt, Is.Not.Empty, $"P{stage} WatchGuide missing LookAt");
                        Assert.That(wg.HowToSolve, Is.Not.Empty, $"P{stage} WatchGuide missing HowToSolve");
                        foreach (var ch in forbiddenGlyphs)
                        {
                            Assert.That(wg.LookAt.Contains(ch), Is.False, $"P{stage} LookAt contains forbidden glyph '{ch}': {wg.LookAt}");
                            Assert.That(wg.HowToSolve.Contains(ch), Is.False, $"P{stage} HowToSolve contains forbidden glyph '{ch}': {wg.HowToSolve}");
                        }
                        if (wg.AnchorKind == WatchAnchorKind.SelfStatus) sawSelfAnchor = true;
                        if (wg.AnchorKind == WatchAnchorKind.WorldPoint && wg.WorldAnchor.HasValue) sawWorldAnchor = true;
                        var bucket = MathF.Round(game.World.Events.Elapsed);
                        map[bucket] = (wg.LookAt, wg.HowToSolve, wg.AnchorKind, wg.AnchorTag);
                    }
                }

                Assert.That(sawSelfAnchor, Is.True, $"P{stage} should anchor status-bar mechanics to SelfStatus");
                if (expectWorldPointAnchor)
                    Assert.That(sawWorldAnchor, Is.True, $"P{stage} should anchor off-arena/edge visual sources to WorldPoint");
                return map;
            }
            finally
            {
                PerRole.ForceSeats = false;
                director.ResetAll();
                game.Dispose();
            }
        }

        var mapA = Collect(branchA: true);
        var mapB = Collect(branchA: false);
        var distinctA = mapA.Values.Select(v => v.LookAt).Distinct().Count();
        Assert.That(distinctA, Is.GreaterThanOrEqualTo(minLessons), $"P{stage} expected >= {minLessons} distinct WatchGuides, got {distinctA}");
        foreach (var (tSec, a) in mapA)
        {
            if (!mapB.TryGetValue(tSec, out var b)) continue;
            Assert.That(b, Is.EqualTo(a),
                $"P{stage} WatchGuide at t={tSec}s differed across opposite random rolls — must never leak this pull's answer!");
        }
    }

    private static void AssertRankOrder(params PartyRole[] roles)
    {
        for (var i = 0; i + 1 < roles.Length; i++)
        {
            var r0 = Array.IndexOf(BirdHdtOrder, roles[i]);
            var r1 = Array.IndexOf(BirdHdtOrder, roles[i + 1]);
            Assert.That(r0, Is.LessThan(r1), $"Expected {roles[i]} (rank {r0}) before {roles[i + 1]} (rank {r1})");
        }
    }
}
