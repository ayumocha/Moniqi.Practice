using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P4Full;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

[TestFixture]
internal class UmadBirdReferenceTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void IceDiagonalPinsBothTeamsAndPreservesFireAndTether(bool southWest)
    {
        var picks = new UmadAssignments { Mode = UmadPracticeSelectionMode.Manual };
        picks.Set(UmadPick.IceSafe, MainTank, southWest ? 2 : 1);
        picks.Set(UmadPick.Fire, MainTank, 2);
        picks.Set(UmadPick.Tether, ShieldHealer, 1);
        Vector2[] expected = southWest
            ? [new(-6.5f,1),new(-1,6.5f),new(-14,1),new(-3,15),new(6.5f,-1),new(1,-6.5f),new(14,-1),new(3,-15)]
            : [new(-1,-6.5f),new(-6.5f,-1),new(-3,-15),new(-14,-1),new(1,6.5f),new(6.5f,1),new(3,15),new(14,1)];
        foreach (var plan in new[] { UmadAssignments.Read(picks.Encode()), picks.ForPlayer(MainTank) })
        {
            var options = new UmadP1FullStateOverrides();
            var rng = new Rng(31);
            plan.Apply(options, rng);
            var state = new UmadP1FullState(rng, options).Gi1;
            Assert.That(state.Ice1DiagonalB, Is.EqualTo(southWest));
            Assert.That(state.DpsGetsTether || state.Fire1IsStack, Is.False);
            foreach (var role in Enum.GetValues<PartyRole>())
                Assert.That(UmadP1FullAi.Gi1Magic1RoleSpot(state, role), Is.EqualTo(expected[(int)role]), role.ToString());
        }
    }

    [Test]
    public void LegacyPicksRetainModeAndSlotsWithoutForcingIce()
    {
        var old = "1" + (int)UmadPracticeSelectionMode.Manual + "00010000" + "20000000" + new string('0', 24 * 8);
        var read = UmadAssignments.Read(old);
        Assert.That(read.Mode, Is.EqualTo(UmadPracticeSelectionMode.Manual));
        Assert.That(read.Get(UmadPick.Tether, ShieldHealer), Is.EqualTo(1));
        Assert.That(read.Get(UmadPick.Fire), Is.EqualTo(2));
        Assert.That(read.Get(UmadPick.IceSafe), Is.Zero);
        Assert.That(read.Encode().Length, Is.LessThanOrEqualTo(256));
    }

    [Test]
    public void TrineScansClockwiseForPartyAndCounterclockwiseForTanks()
    {
        int[] tanks = [0,5,4,3,2,1], party = [1,2,3,4,5];
        int count = 0;
        for (int a = 0; a < 4; a++)
        for (int b = a+1; b < 5; b++)
        for (int c = b+1; c < 6; c++)
        {
            int[] wave = [a,b,c];
            var expected = (party.First(wave.Contains), tanks.First(wave.Contains));
            Assert.That(UmadP2FullState.PickTrineSafePair(wave), Is.EqualTo(expected), $"{a}{b}{c}");
            count++;
        }
        Assert.That(count, Is.EqualTo(20));
    }

    [Test]
    public void TrineNearBaitFollowsTheCenterAndWaitsForTheSecondBlast()
    {
        var west = UmadP2FullAi.TrineSpots([1,3,5], 4, true);
        Assert.That(Vector2.Distance(west.Near, new(-9.25f, 0)), Is.LessThan(.6f));
        Assert.That(Vector2.Distance(west.Far, new(-13.8f, -13.6f)), Is.LessThan(3f));
        Assert.That(west.Entry.Y, Is.LessThan(-1.6f));
        Assert.That(west.Party.X, Is.GreaterThan(11f));
        Assert.That(west.Party.Y, Is.InRange(-8f, -4f));
        var flipped = UmadP2FullAi.TrineSpots([1,3,5], 4, false);
        Assert.That(Vector2.Distance(flipped.Near, new(-5.93f, -7.19f)), Is.LessThan(1f));
        Assert.That(flipped.Entry, Is.EqualTo(flipped.Near));
        Assert.That(flipped.Far, Is.EqualTo(west.Far));
        Assert.That(flipped.Party, Is.EqualTo(west.Party));
        var southWest = UmadP2FullAi.TrineSpots([1,3,4], 5, true);
        Assert.That(Vector2.Distance(southWest.Near, new(-9.07f, 1.67f)), Is.LessThan(2f));
        Assert.That(Vector2.Distance(southWest.Far, new(-15.32f, 10.19f)), Is.LessThan(3.5f));
        Assert.That(Vector2.Distance(southWest.Party, new(12.44f, -6.27f)), Is.LessThan(1f));
    }

    [Test]
    public void TrineAllWaveOrdersKeepTheInnerBaitClearOfLaterVertices()
    {
        var count = 0;
        for (var a = 0; a < 4; a++)
        for (var b = a + 1; b < 5; b++)
        for (var c = b + 1; c < 6; c++)
        {
            int[] first = [a,b,c];
            var remaining = Enumerable.Range(0, 6).Except(first).ToArray();
            foreach (var second in remaining)
            foreach (var right in new[] { true, false })
            {
                var (entry, mt, st, group) = UmadP2FullAi.TrineSpots(first, second, right);
                var label = $"{a}{b}{c}/{second}, centerRight={right}";
                var last = remaining.Where(i => i != second).ToArray();
                foreach (var v in UmadP2FullState.GetWaveVertices([second], false, right))
                foreach (var pos in new[] { entry, st, group })
                    Assert.That(Vector2.Distance(pos, v), Is.GreaterThan(6.3f), label);
                foreach (var v in UmadP2FullState.GetWaveVertices(last, true, right))
                foreach (var pos in new[] { mt, st, group })
                    Assert.That(Vector2.Distance(pos, v), Is.GreaterThan(6.3f), label);
                Assert.That(mt.Length(), Is.InRange(8f, 10f), label);
                Assert.That(st.Length(), Is.InRange(18f, 19.7f), label);
                Assert.That(group.Length(), Is.InRange(13f, 15f), label);
                Assert.That(Vector2.Distance(mt, st), Is.GreaterThan(7f), label);
                Assert.That(Vector2.Distance(mt, group), Is.GreaterThan(7f), label);
                Assert.That(Vector2.Distance(st, group), Is.GreaterThan(7f), label);
                count++;
            }
        }
        Assert.That(count, Is.EqualTo(120));
    }

    [Test]
    public void TrueEyesFaceBossAndFalseEyesFaceEachOther()
    {
        foreach (var dir in new[] { Vector3.UnitZ, Vector3.Normalize(new Vector3(1,0,1)), Vector3.Normalize(new Vector3(-1,0,1)) })
        foreach (var sign in new[] { 1, -1 })
        {
            var side = new Vector3(dir.Z,0,-dir.X) * sign;
            var eye = dir * 8 + side;
            var other = dir * 8 - side;
            var facing = new Placement(eye,0).Face(UmadP4FullAi.EyeTarget(true, other));
            Assert.That(facing.IsLookingAt(Vector3.Zero), Is.True);
            Assert.That(facing.IsLookingAt(other), Is.False);
            Assert.That(UmadP4FullAi.EyeTarget(false, other), Is.EqualTo(other));
        }
    }

    [Test]
    public void TethersReplaceDeadSeatsOnlyAtSelection()
    {
        var state = new UmadP1FullState(new Rng(2), new() { Gi1 = { DpsGetsTether = false } }).Gi1;
        state.SnapshotTethers(role => role != ShieldHealer, new Rng(23));
        Assert.That(state.TetherTargets.Distinct().Count(), Is.EqualTo(4));
        Assert.That(state.IsTethered(ShieldHealer), Is.False);
        Assert.That(state.TetherTargets.Count(role => role.IsDps()), Is.EqualTo(1));
    }

    [TestCase(TelePortentDirection.Left, 0,-12, 6,-12)]
    [TestCase(TelePortentDirection.Down, -12,0, -12,-6)]
    [TestCase(TelePortentDirection.Right, 0,12, -6,12)]
    [TestCase(TelePortentDirection.Up, 12,0, 12,6)]
    public void SameArrowsStartCardinalThenStepUpstream(TelePortentDirection dir, int x1, int z1, int x2, int z2)
    {
        Assert.That(UmadP1FullAi.GetSameArrowSpot(dir,true), Is.EqualTo(new Vector2(x1,z1)));
        Assert.That(UmadP1FullAi.GetSameArrowSpot(dir,false), Is.EqualTo(new Vector2(x2,z2)));
    }

    [Test]
    public void FirewallKeepsClosestOfEachRoleAndHandlesDeaths()
    {
        PartyRole[] crowded = [MainTank,RegenHealer,ShieldHealer,MeleeDpsA,OffTank,CasterDps,MeleeDpsB,PhysRangedDps];
        Assert.That(UmadP3FullScenario.ChaosParty(crowded), Is.EquivalentTo(new[] { MainTank,RegenHealer,MeleeDpsA,CasterDps }));
        Assert.That(UmadP3FullScenario.ChaosParty(crowded.Reverse().ToArray()), Is.EquivalentTo(new[] { OffTank,ShieldHealer,MeleeDpsB,PhysRangedDps }));
        Assert.That(UmadP3FullScenario.ChaosParty(crowded[..3]), Is.EqualTo(crowded[..3]));
    }

    [Test]
    public void HandbookUsesPlayerCuesAndExplicitHandoffs()
    {
        static string Guide(int stage) => string.Join(" ", UmadTeaching.OverviewForStage(stage).Chapters!
            .Select(x => $"{x.Title} {x.Principle} {x.WatchFor} {x.BirdPfSolution}"));
        Assert.That(Guide(1), Does.Not.Contain("上火下冰").And.Contain("H2 认 D").And.Contain("反方向"));
        Assert.That(Guide(2), Does.Contain("同图标").And.Contain("踩塔结算瞬间")
            .And.Contain("原左去新左").And.Contain("右扇或右钢去新右").And.Not.Contain("靠前者取左位")
            .And.Contain("相邻位置若是第二轮").And.Contain("ST 在同一区域贴边").And.Contain("由场边往内一环"));
        Assert.That(Guide(3), Does.Contain("锁1、攻2、攻3").And.Contain("禁2 单独").And.Not.Contain("同时击杀"));
        Assert.That(Guide(3), Does.Contain("全员存活").And.Contain("按职能").And.Contain("同侧").And.Contain("不同组")
            .And.Contain("α 打卡奥斯").And.Contain("β 打艾克斯迪斯"));
        Assert.That(Guide(4), Does.Contain("并排面向 BOSS").And.Not.Contain("绿色面向箭头"));
        Assert.That(Guide(4), Does.Contain("不互看").And.Contain("背对双眼").And.Contain("假眼(互看)")
            .And.Not.Contain("必须【背对】").And.Not.Contain("互相背对"));
        Assert.That(Guide(5), Does.Contain("换仇不交换状态").And.Contain("第 3 波安全区"));
    }
}
