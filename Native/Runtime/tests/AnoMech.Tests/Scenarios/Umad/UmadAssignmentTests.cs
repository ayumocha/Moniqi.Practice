using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P4Full;
using AnoMech.Scenarios.Umad.P5Full;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadPick;

namespace AnoMech.Tests;

[NonParallelizable]
internal class UmadAssignmentTests
{
    private static UmadAssignments Manual() => new() { Mode = UmadPracticeSelectionMode.Manual };

    [Test]
    public void EveryOptionSurvivesRoundTripWithoutChangingUnrelatedFields()
    {
        foreach (var f in UmadAssignments.Fields)
        for (int value = 1; value <= f.Choices.Length; value++)
        {
            var p = Manual();
            p.Set(f.Key, ShieldHealer, value);
            Assert.That(p.Conflict(), Is.Null, f.Label);
            var copy = UmadAssignments.Read(p.Encode());
            Assert.That(copy.Get(f.Key, ShieldHealer), Is.EqualTo(value), f.Label);
            Assert.That(copy.Get(f.Key, MainTank), Is.EqualTo(f.Global ? value : 0));
            copy.Reset(f.Stage);
            Assert.That(copy.Encode(), Is.EqualTo(Manual().Encode()));
        }
    }

    [Test]
    public void SavedConfigurationKeepsLocalAndHostSeparateAndDoesNotRestoreAutomation()
    {
        var local = Manual();
        local.Set(Laser, ShieldHealer, 2);
        var room = Manual();
        room.Set(Laser, MainTank, 1);
        var cfg = new Configuration();
        Assert.That(cfg.UmadDamage, Is.EqualTo(50));
        Assert.That(cfg.UmadHealing, Is.EqualTo(80));
        Assert.That(cfg.UmadReduction, Is.EqualTo(60));
        Assert.That(cfg.UmadAiTankReduction, Is.Zero);
        cfg.UmadAiTankReductionPercent = 61;
        Assert.That(cfg.UmadAiTankReduction, Is.Zero);
        cfg.UmadAiTankReductionPercent = 23;
        cfg.UmadReductionPercent = 0;
        cfg.UmadHealingPercent = 19;
        cfg.UmadDamagePercent = 0;
        cfg.PracticeUi!.SoloPicks = local.Encode();
        cfg.PracticeUi.HostPicks = room.Encode();
        cfg.PracticeUi.StageChoices[2] = 3;
        cfg.PracticeUi.LastStage = 3;
        cfg.PracticeUi.LastProtected = true;
        cfg.PracticeUi.LastSpeed = .75f;
        cfg.PracticeUi.Reroll = false;
        var restored = JsonSerializer.Deserialize<Configuration>(JsonSerializer.Serialize(cfg))!;
        Assert.That(restored.UmadDamage, Is.Zero);
        Assert.That(restored.UmadReduction, Is.Zero);
        Assert.That(restored.UmadAiTankReduction, Is.EqualTo(23));
        Assert.That(restored.UmadHealing, Is.EqualTo(19));
        Assert.That(restored.AiHealingBonusPercent, Is.EqualTo(15));
        Assert.That(restored.AiDamageBonusPercent, Is.EqualTo(15));
        var ui = restored.PracticeUi!;
        Assert.That((ui.LastStage, ui.StageChoices[2], ui.LastProtected, ui.LastSpeed, ui.Reroll), Is.EqualTo((3, 3, true, .75f, false)));
        Assert.That(UmadAssignments.Read(ui.SoloPicks).ForPlayer(MainTank).Get(Laser, MainTank), Is.EqualTo(2));
        Assert.That(UmadAssignments.Read(ui.HostPicks).Get(Laser, MainTank), Is.EqualTo(1));
    }

    [TestCase(UmadPick.Tether, 1, 2)]
    [TestCase(UmadPick.Gravity, 1, 2)]
    [TestCase(UmadPick.Poison, 1, 1)]
    [TestCase(UmadPick.Towers, 1, 1)]
    [TestCase(UmadPick.Element, 2, 2)]
    [TestCase(UmadPick.Number, 8, 8)]
    [TestCase(UmadPick.Eye, 1, 1)]
    [TestCase(UmadPick.Holy, 1, 2)]
    public void RejectContradictions(UmadPick pick, int mt, int st)
    {
        var p = Manual();
        p.Set(pick, MainTank, mt);
        p.Set(pick, OffTank, st);
        Assert.That(p.Conflict(), Is.Not.Null);
        Assert.That(UmadAssignments.Read(p.Encode()).Mode, Is.EqualTo(UmadPracticeSelectionMode.SmartRotation));
    }

    [Test]
    public void RejectIncompatibleBombAndEyeAndDuplicateDebuffs()
    {
        var p = Manual();
        p.Set(EyeTruth, MainTank, 1);
        p.Set(Eye, ShieldHealer, 1);
        p.Set(Bomb, ShieldHealer, 2);
        Assert.That(p.Conflict(), Is.Not.Null);
        p.Reset(4);
        foreach (var r in new[] { MainTank, OffTank, ShieldHealer }) p.Set(Debuff, r, 3);
        Assert.That(p.Conflict(), Is.Not.Null);
        p.Reset(5);
        foreach (var r in new[] { MainTank, OffTank, ShieldHealer }) p.Set(Laser, r, 2);
        Assert.That(p.Conflict(), Is.Not.Null);
    }

    [Test]
    public void AssignmentsHoldAcrossSeedsWithoutChangingGroupCounts()
    {
        var p = Manual();
        p.Set(Poison, MainTank, 1);
        p.Set(Laser, MainTank, 2);
        p.Set(Laser, ShieldHealer, 1);
        p.Set(Arrows, ShieldHealer, 1);
        p.Set(UmadPick.Towers, MainTank, 2);
        p.Set(UmadPick.Towers, ShieldHealer, 1);
        p.Set(Element, MainTank, 2);
        p.Set(Element, ShieldHealer, 1);
        p.Set(Number, MainTank, 8);
        p.Set(Number, ShieldHealer, 1);
        p.Set(Wind, ShieldHealer, 1);
        p.Set(Line, ShieldHealer, 2);
        p.Set(Eye, ShieldHealer, 1);
        p.Set(Bomb, ShieldHealer, 2);
        p.Set(Holy, ShieldHealer, 1);
        p.Set(Debuff, ShieldHealer, 3);
        Assert.That(p.Conflict(), Is.Null);
        var rolls = new HashSet<string>();
        for (var seed = 1; seed <= 64; ++seed)
        {
            var rng = new Rng(seed);
            var a = new UmadP1FullStateOverrides();
            p.Apply(a, rng);
            var image = new UmadP1FullState(rng, a);
            Assert.That(image.Gi1.Trap1Support, Is.EqualTo(MainTank));
            Assert.That(image.Gi1.LaserTargets, Does.Contain(ShieldHealer).And.Not.Contain(MainTank));
            Assert.That(image.Gi1.LaserTargets.Count(r => r.IsDps()), Is.EqualTo(2));
            Assert.That(image.Gi1.LaserTargets.Distinct().Count(), Is.EqualTo(4));
            rolls.Add(string.Join(",", image.Gi1.LaserTargets));
            var b = new UmadP2FullStateOverrides();
            p.Apply(b, rng);
            Assert.That(b.Forsaken.SupportStackRole, Is.AnyOf(OffTank, ShieldHealer));
            var c = new UmadP3FullStateOverrides();
            p.Apply(c, rng);
            var roles = Enum.GetValues<PartyRole>();
            var nums = rng.Shuffle(roles).ToList();
            c.Assignments!.AssignNumbers(nums);
            Assert.That((nums[7], nums[0], nums.Distinct().Count()), Is.EqualTo((MainTank, ShieldHealer, 8)));
            var support = roles[..4];
            p.AssignElements(support, roles[4..], rng);
            Assert.That((support[0], support[1]), Is.EqualTo((ShieldHealer, MainTank)));
            int head = 3;
            p.AssignWind(roles, ref head, rng);
            Assert.That(roles[..head], Does.Contain(ShieldHealer));
            var d = new UmadP4FullStateOverrides();
            p.Apply(d, rng);
            Assert.That(d.KefkaSays.Wave1![0], Is.EqualTo(ShieldHealer));
            Assert.That(d.KefkaSays.ExdeathCast1Real, Is.False);
            var e = new UmadP5FullStateOverrides();
            p.Apply(e, rng);
            Assert.That(e.HolySeats, Does.Contain(ShieldHealer).And.Not.Contain(MainTank));
            Assert.That(e.HolySeats!.Distinct().Count(), Is.EqualTo(3));
        }
        Assert.That(rolls.Count, Is.GreaterThan(1));
    }
}
