using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P4Full;

internal sealed class UmadP4FullScenario(int drillSliceIndex = 0) : IUmadStage
{
    private readonly UmadDrillSliceSpec drillSpec = UmadPracticeDirector.GetSliceSpec(4, drillSliceIndex);
    public bool IsDrillSlice => !drillSpec.IsFull;
    public float DrillCompleteAt => IsDrillSlice ? MathF.Max(4f, drillSpec.EndFightTime - drillSpec.ShiftSeconds) : 132.57f;
    public UmadDrillSliceSpec DrillSpec => drillSpec;
    private float DrillShift => drillSpec.ShiftSeconds;
    private float DrillEndFightTime => drillSpec.EndFightTime;

    public const float PreKefkaSaysOffsetSec = 3.72f;

    public void PlanDefense(UmadDefenseAi plan)
    {
        void PlanGroup(float at)
        {
            if (IsDrillSlice && (at < DrillShift || at > DrillEndFightTime)) return;
            plan.Group(at - DrillShift);
        }
        // Grand Cross is cast by Neo Exdeath, outside the attackable boss list.
        PlanGroup(PreKefkaSaysOffsetSec + 16.51f);
        PlanGroup(PreKefkaSaysOffsetSec + 20.37f);
        PlanGroup(PreKefkaSaysOffsetSec + 31.43f);
        PlanGroup(PreKefkaSaysOffsetSec + 35.30f);
        PlanGroup(PreKefkaSaysOffsetSec + 50.26f);
        PlanGroup(75.6f);
        PlanGroup(100.7f);
    }

    internal UmadAssignments? Picks { get; init; }
    private readonly UmadP4FullStateOverrides options = new();

    private UmadP4FullState state = null!;
    private UmadP4KefkaSaysState ks = null!;
    private SimWorld world = null!;
    private EnemyCastHelpers helpers = null!;
    private SimParty party = null!;
    private SimEnemy? kefka, neoExdeath, chaos;

    private void AtCombat(float t, Action action)
    {
        if (IsDrillSlice && (t < DrillShift || t > DrillEndFightTime)) return;
        world.Events.Add(t - DrillShift, action);
    }

    private void AtKs(float t, Action action) => AtCombat(PreKefkaSaysOffsetSec + t, action);

    private void AtRaw(float elapsedSeconds, Action action) => world.Events.Add(elapsedSeconds, action);

    private SimCharacter? Leader() => kefka != null && world.SimEvents.Listener is UmadRun run
        ? run.Ranked(kefka) : party.Get(PartyRole.MainTank);

    public IReadOnlyList<SimEnemy> Bosses => kefka is null ? [] : [kefka];

    public void Start(SimWorld worldParam, EnemyCastHelpers casters)
    {
        helpers = casters;
        world = worldParam;
        party = worldParam.Party;

        if (Picks is { Mode: UmadPracticeSelectionMode.Manual })
            Picks.Apply(options, world.Rng.Fork("umad.p4.picks"));
        else if (Picks?.Mode != UmadPracticeSelectionMode.Random)
            UmadPracticeDirector.Active.ApplyP4(options, world);
        state = new UmadP4FullState(world, options);
        UmadPracticeDirector.Active.ObserveP4(state, party.PlayerRole);
        ks = state.KefkaSays;

        new UmadP4FullAi().Run(state, world, DrillShift, DrillEndFightTime);
        UmadTeaching.AttachP4(state, world, DrillShift, DrillEndFightTime);

        ScheduleKefka();
        ScheduleNeoExdeath();
        ScheduleChaos();
        if (IsDrillSlice) PrepareDrillSliceState();
        ScheduleKefkaLightning();
        ScheduleKefkaBlizzard();
        ScheduleChaosRaidwides();
        ScheduleAntilights();
        ScheduleChaosMysteries();
        ScheduleNeoExdeathElementsAndShrieks();
        ScheduleInstanceEvents();
        ScheduleDebuffs();
        ScheduleAccelerationBomb();
    }

    private void PrepareDrillSliceState()
    {
        if (drillSpec.SliceIndex != 2) return;
        // Pre-apply Wave 1 & Wave 2 debuffs and stored Chaos statuses with exact remaining durations.
        AtRaw(0.30f, () =>
        {
            var ksNow = (DrillShift + 0.30f) - PreKefkaSaysOffsetSec;
            ushort[] debuffs = [StatusId.AccelerationBomb, StatusId.AccelerationBomb, StatusId.ForkedLightning, StatusId.CompressedWater];

            var w1Elapsed = ksNow - 20.36f;
            var d1 = ks.Wave1First ? 51f : 76f;
            float[] durationW1 = [51f, 76f, d1, d1];
            ks.Wave1.ForEach((i, c) =>
            {
                var rem = durationW1[i % 4] - w1Elapsed;
                if (rem > 0.5f) c.AddStatus(debuffs[i % 4], rem);
            });
            var shriek1Rem = 60f - w1Elapsed;
            if (shriek1Rem > 0.5f)
            {
                ks.Wave1.Get(0)?.AddStatus(StatusId.CursedShriek, shriek1Rem);
                ks.Wave1.Get(4)?.AddStatus(StatusId.CursedShriek, shriek1Rem);
            }

            var chaos0Rem = ks.ChaosMysteries[0].Cast.DurationFirst - (ksNow - 27.28f);
            if (chaos0Rem > 0.5f)
                party.ForEachActive(c => c.AddStatus(ks.ChaosMysteries[0].Cast.Status, chaos0Rem));

            var w2Elapsed = ksNow - 35.28f;
            var d2 = ks.Wave1First ? 61f : 36f;
            float[] durationW2 = [61f, 36f, d2, d2];
            ks.Wave2.ForEach((i, c) =>
            {
                var rem = durationW2[i % 4] - w2Elapsed;
                if (rem > 0.5f) c.AddStatus(debuffs[i % 4], rem);
            });
            var shriek2Rem = 69f - w2Elapsed;
            if (shriek2Rem > 0.5f)
            {
                ks.Wave2.Get(0)?.AddStatus(StatusId.CursedShriek, shriek2Rem);
                ks.Wave2.Get(4)?.AddStatus(StatusId.CursedShriek, shriek2Rem);
            }

            var chaos1Rem = ks.ChaosMysteries[1].Cast.DurationSecond - (ksNow - 40.99f);
            if (chaos1Rem > 0.5f)
                party.ForEachActive(c => c.AddStatus(ks.ChaosMysteries[1].Cast.Status, chaos1Rem));
        });
    }

    private void ScheduleKefka()
    {
        kefka = world.SpawnEnemy(UmadRun.BossConfig(4));

        AtCombat(2.05f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));

        AtKs(1.36f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(1.45f, () => kefka?.Cast(ActionId.KefkaSays, animationLock: 3.1f));
        AtKs(9.41f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(9.59f, () => kefka?.Cast(ActionId.KefkaPoof, animationLock: 1.1f));
        AtKs(10.93f, () => kefka?.AttachLockonVfx(ks.Mystery[0].Blizzard.Lockon));
        AtKs(10.93f, () => kefka?.AttachLockonVfx(ks.Mystery[0].Lightning.Lockon));
        AtKs(11.02f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        AtKs(17.45f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(20.49f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(23.53f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(25.85f, () => kefka?.AttachLockonVfx(ks.Mystery[1].Blizzard.Lockon));
        AtKs(25.85f, () => kefka?.AttachLockonVfx(ks.Mystery[1].Lightning.Lockon));
        AtKs(25.94f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        AtKs(31.57f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(34.61f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(37.64f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(40.68f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(40.99f, () => kefka?.AttachLockonVfx(ks.Mystery[2].Blizzard.Lockon));
        AtKs(40.99f, () => kefka?.AttachLockonVfx(ks.Mystery[2].Lightning.Lockon));
        AtKs(41.08f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        AtKs(48.76f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));

        AtKs(49.25f, () => kefka?.Cast(ActionId.KefkaRest, animationLock: 2.1f));
        AtKs(53.05f, () => kefka?.SetModelState((byte)0x04));
        AtKs(66.10f, () => kefka?.Cast(ActionId.KefkaUnrest, animationLock: 2.1f));
        AtKs(66.91f, () => kefka?.SetModelState((byte)0x00));

        AtKs(68.20f, () => kefka?.Cast(ActionId.ManaCharge, animationLock: 3.1f));
        AtKs(72.00f, () => kefka?.AddStatus(StatusId.ManaCharge));
        AtKs(73.20f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));

        AtKs(74.37f, () => kefka?.AddStatus(StatusId.ThunderCharged));
        AtKs(74.37f, () => kefka?.AttachLockonVfx(ks.Mystery[3].Lightning.Lockon));
        AtKs(74.45f, () =>
        {
            kefka?.Cast(ActionId.ThrummingThunderIII_Cast, animationLock: 3.1f);
        });
        AtKs(81.24f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(84.28f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(84.60f, () => kefka?.Cast(UmadActions.UltimaUpsurge));

        AtKs(92.33f, () => kefka?.AddStatus(StatusId.BlizzardCharged));
        AtKs(92.33f, () => kefka?.AttachLockonVfx(ks.Mystery[3].Blizzard.Lockon));
        AtKs(92.41f, () =>
        {
            kefka?.Cast(ActionId.BlizzardIIIBlowout_Cast, animationLock: 3.1f);
        });
        AtKs(98.13f, () => kefka?.RemoveStatus(StatusId.ManaCharge));

        AtKs(100.41f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(103.45f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(103.54f, () => kefka?.AttachLockonVfx(ks.ManaReleaseBlizzardLockon));
        AtKs(103.54f, () => kefka?.AttachLockonVfx(ks.ManaReleaseLightningLockon));
        AtKs(103.63f, () =>
        {
            kefka?.Cast(ActionId.ManaRelease, animationLock: 3.1f);
        });
        AtKs(111.56f, () => kefka?.RemoveStatus(StatusId.BlizzardCharged));
        AtKs(111.56f, () => kefka?.RemoveStatus(StatusId.ThunderCharged));
        AtKs(113.51f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(116.51f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));
        AtKs(119.54f, () => kefka?.Cast(UmadActions.AutoAttack, Leader()));

        AtCombat(127.58f, () => kefka?.Cast(UmadActions.UltimaUpsurge));
    }

    private void ScheduleNeoExdeath()
    {
        world.Events.Add(0f, () => neoExdeath = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NeoExdeath,
            NameId: BNpcNameId.NeoExdeath,
            Level: 100,
            Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            LayoutId: BNpcLayoutId.NeoExdeath,
            Placement: new Placement(new Vector3(20.000f, 0.000f, 0.000f), -1.570f))));

        AtKs(6.32f, () => neoExdeath?.SetPosition(new Placement(new Vector3(14.142f, 0.000f, -14.142f), -0.785f)));
        AtKs(6.46f, () => neoExdeath?.PlayActionTimeline(TimelineId.NeoExdeathShow));

        AtKs(11.28f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.Wave1TrueVal, overrideStacks: true));
        AtKs(11.37f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        AtKs(21.82f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        AtKs(26.21f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.Wave2TrueVal, overrideStacks: true));
        AtKs(26.30f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        AtKs(36.81f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        AtKs(41.17f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.Wave3TrueVal, overrideStacks: true));
        AtKs(41.26f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        AtKs(51.76f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));

        AtKs(53.28f, () => neoExdeath?.PlayActionTimeline(ActionTimelineId.WarpStart));
        AtKs(55.25f, () => neoExdeath?.SetPosition(ks.NeoExdeathDirection.Apply(new Placement(new Vector3(0, 0, -20), 0))));
        AtKs(55.58f, () => neoExdeath?.PlayActionTimeline(TimelineId.NeoExdeathShow));

        AtKs(57.30f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.Wave4TrueVal, overrideStacks: true));
        AtKs(57.39f, () => neoExdeath?.Cast(ks.Antilights[0].ResolveFloodAction, animationLock: 3.1f));

        AtKs(65.52f, () => neoExdeath?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void ScheduleChaos()
    {
        world.Events.Add(0f, () => chaos = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Chaos,
            NameId: BNpcNameId.Chaos,
            Level: 100,
            Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            LayoutId: BNpcLayoutId.ChaosP4,
            Placement: new Placement(new Vector3(-18.000f, 0.000f, 0.000f), 1.570f))));

        AtKs(6.37f, () => chaos?.SetPosition(new Placement(new Vector3(-12.728f, 0.000f, -12.728f), 0.785f)));
        AtKs(6.46f, () => chaos?.PlayActionTimeline(ActionTimelineId.WarpEnd));

        AtKs(16.42f, () => chaos?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.ChaosMysteries[0].StatusValue, overrideStacks: true));
        AtKs(16.51f, () => chaos?.Cast(ks.ChaosMysteries[0].Cast.Action, animationLock: 3.0f));
        AtKs(31.35f, () => chaos?.RemoveStatus(StatusId.KefkaLiesVfx));
        AtKs(31.35f, () => chaos?.AddStatus(StatusId.KefkaLiesVfx, stacks: ks.ChaosMysteries[1].StatusValue, overrideStacks: true));
        AtKs(31.43f, () => chaos?.Cast(ks.ChaosMysteries[1].Cast.Action, animationLock: 3.0f));

        AtKs(43.49f, () => chaos?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void ScheduleKefkaLightning()
    {
        Placement[] placements =
        [
            new(new(24.75f, 0f, -3.54f), -MathF.PI / 4),
            new(new(17.68f, 0f, -10.61f), -MathF.PI / 4),
            new(new(10.61f, 0f, -17.68f), -MathF.PI / 4),
            new(new(3.54f, 0f, -24.75f), -MathF.PI / 4),
        ];
        float[] lightTiming = [11.02f, 25.94f, 41.08f, 74.45f, 110.63f];
        for (var i = 0; i < 4; i++)
        {
            for (var k = 0; k < 5; k++)
            {
                var mystery = ks.Mystery[k];
                var real = (i + mystery.LightningOffset) % 2 == 0;
                var location = placements[i].MulX(mystery.LightningOrientation).MulRot(mystery.LightningOrientation);
                if (real)
                    AtKs(lightTiming[k], () => helpers.Cast(kefka, UmadActions.WithDamageDown(mystery.Lightning.Damage), at: location));
                else if (mystery.Lightning.OmenAction != 0)
                    AtKs(lightTiming[k], () => helpers.Cast(kefka, mystery.Lightning.OmenAction, at: location, animationLock: 1.1f));
            }
        }
    }

    private void ScheduleKefkaBlizzard()
    {
        float[] blizzTiming = [11.02f, 25.94f, 41.08f, 92.41f, 110.63f];
        for (var i = 0; i < 4; i++)
        {
            var from = new Placement(Vector3.Zero, MathF.PI / 2 * i + MathF.PI / 4);
            for (var k = 0; k < 5; k++)
            {
                var mystery = ks.Mystery[k];
                var real = (i + mystery.BlizzardOffset) % 2 == 0;
                if (real)
                    AtKs(blizzTiming[k], () => helpers.Cast(kefka, UmadActions.WithDamageDown(mystery.Blizzard.Damage), at: from));
                else if (mystery.Blizzard.OmenAction != 0)
                    AtKs(blizzTiming[k], () => helpers.Cast(kefka, mystery.Blizzard.OmenAction, at: from, animationLock: 1.1f));
            }
        }
    }

    private void ScheduleChaosRaidwides()
    {
        var center = new Placement(Vector3.Zero, 0f);
        AtKs(16.51f, () => helpers.Cast(chaos, ks.ChaosMysteries[0].Cast.Raidwide, at: center));
        AtKs(31.43f, () => helpers.Cast(chaos, ks.ChaosMysteries[1].Cast.Raidwide, at: center));
    }

    private void ScheduleAntilights()
    {
        AtKs(57.39f, () => helpers.Cast(neoExdeath, UmadActions.EdgeOfDeath, at: ks.NeoExdeathDirection.Apply(new Placement(new Vector3(0, 0, -20), 0))));
        AtKs(57.39f, () => CastAntilight(0, -9.5f));
        AtKs(57.39f, () => CastAntilight(1, 9.5f));
    }

    private void CastAntilight(int index, float x)
    {
        var action = ks.Antilights[index].Action;
        var wound = action.ActionId == ActionId.WhiteAntilight ? StatusId.WhiteWound : StatusId.BlackWound;
        helpers.Cast(neoExdeath, action with
        {
            CaptureActorState = true,
            Effects = [new AntilightHit(wound, ks.Wave3True),
                EnemyActionEffects.RemoveStatus(StatusId.WhiteWound),
                EnemyActionEffects.RemoveStatus(StatusId.BlackWound),
                EnemyActionEffects.ApplyStatus(wound, 0f, delayToEffectResult: true)]
        }, at: ks.NeoExdeathDirection.Apply(new Placement(new Vector3(x, 0f, -20f), 0f)));
    }

    private sealed class AntilightHit(ushort wound, bool real) : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var member in hits)
            {
                if (ctx.IsKilled(member) || !member.IsAlive() || member.ResurrectionActionLocked) continue;
                var same = member.HasStatus(wound) == real;
                if (same && member.HasStatus(StatusId.BeyondDeath))
                {
                    ctx.ShowDamage(member, member.MaxHealth * 3, DamageKind.Unique);
                    if (real)
                    {
                        ctx.ReduceToOne(member);
                        member.RemoveStatus(StatusId.BeyondDeath);
                    }
                    else ctx.Kill(member, "inverted Beyond Death");
                    continue;
                }
                var amount = same ? 66_000u : 999u;
                ctx.ShowDamage(member, amount, DamageKind.Unique);
                ctx.TakeHealth(member, amount, DamageKind.Unique);
            }
        }
    }

    private readonly Dictionary<SimCharacter, uint> fieldDamage = [];
    public void OnDamageApplied(DamageApplied hit)
    {
        if (hit.Target.Actor is ISimPartyMember && hit.TargetStatuses.Contains(StatusId.AllaganField))
            fieldDamage[hit.Target.Actor] = fieldDamage.GetValueOrDefault(hit.Target.Actor) + hit.ActualDelta;
    }

    private sealed class FieldSurge(uint amount) : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var member in hits)
            {
                ctx.ShowDamage(member, amount, DamageKind.Unique);
                ctx.TakeHealth(member, amount, DamageKind.Unique);
            }
        }
    }

    private void ScheduleChaosMysteries()
    {
        for (var i = 0; i < 8; i++)
        {
            var role = (PartyRole)i;
            AtKs(87.36f, () => helpers.Cast(chaos, ks.InfernoMystery.Solution, at: party.Get(role)!.Placement()));
            AtKs(110.07f, () => helpers.Cast(chaos, ks.TsunamiMystery.Solution, at: party.Get(role)!.Placement()));
        }
    }

    private void ScheduleNeoExdeathElementsAndShrieks()
    {
        for (var i = 0; i < 4; i++)
        {
            var targetId = i * 2 + 1 + (i + 1) % 2;
            var shriekTargetId = i * 4;
            var bolt = i % 2 == 0;
            var first = DeathElement(bolt, stack: bolt ^ ks.ElemTrue[0]);
            var second = DeathElement(bolt, stack: bolt ^ ks.ElemTrue[1]);

            AtKs(71.37f, () => helpers.Cast(neoExdeath, first, ks.ElemRoles[0].Get(targetId), at: ks.ElemRoles[0].Get(targetId)!.Placement()));
            if (i < 2)
                AtKs(80.49f, () => helpers.Cast(neoExdeath, DeathShriek(ks.Wave1True), at: new Placement(ks.Wave1.Get(shriekTargetId)!.Position, 0f)));
            AtKs(96.48f, () => helpers.Cast(neoExdeath, second, ks.ElemRoles[1].Get(targetId), at: new Placement(ks.ElemRoles[1].Get(targetId)!.Position, 0f)));
            if (i < 2)
                AtKs(104.39f, () => helpers.Cast(neoExdeath, DeathShriek(ks.Wave2True), at: new Placement(ks.Wave2.Get(shriekTargetId)!.Position, 0f)));
        }
    }

    private void ScheduleInstanceEvents()
    {
        AtKs(1.45f, () => world.Map.DirectorUpdate(0x80000027U, 0x1FU, 0x2U, 0x1BDBU, 0x40004142U));
        AtKs(9.50f, () => world.Map.DirectorUpdate(0x80000027U, 0x20U, 0x2U, 0x1BDBU, 0x40004142U));
        AtKs(103.36f, () => world.Map.DirectorUpdate(0x80000027U, 0x4U, 0x2U, 0x1BDBU, 0x40004142U));
        AtKs(119.94f, () => world.Map.DirectorUpdate(0x80000027U, 0x21U, 0x2U, 0x1BDBU, 0x40004142U));
    }

    private void ScheduleDebuffs()
    {
        ushort[] debuffs = [StatusId.AccelerationBomb, StatusId.AccelerationBomb, StatusId.ForkedLightning, StatusId.CompressedWater];
        var d1 = ks.Wave1First ? 51f : 76f;
        float[] durationW1 = [51f, 76f, d1, d1];
        AtKs(20.36f, () =>
        {
            ks.Wave1.ForEach((i, c) => c.AddStatus(debuffs[i % 4], durationW1[i % 4]));
            ks.Wave1.Get(0)?.AddStatus(StatusId.CursedShriek, 60f);
            ks.Wave1.Get(4)?.AddStatus(StatusId.CursedShriek, 60f);
        });

        AtKs(27.28f, () =>
        {
            party.ForEachActive(c => c.AddStatus(ks.ChaosMysteries[0].Cast.Status, ks.ChaosMysteries[0].Cast.DurationFirst));
        });

        var d2 = ks.Wave1First ? 61f : 36f;
        float[] durationW2 = [61f, 36f, d2, d2];
        AtKs(35.28f, () =>
        {
            ks.Wave2.ForEach((i, c) => c.AddStatus(debuffs[i % 4], durationW2[i % 4]));
            ks.Wave2.Get(0)?.AddStatus(StatusId.CursedShriek, 69f);
            ks.Wave2.Get(4)?.AddStatus(StatusId.CursedShriek, 69f);
        });

        AtKs(40.99f, () =>
        {
            party.ForEachActive(c => c.AddStatus(ks.ChaosMysteries[1].Cast.Status, ks.ChaosMysteries[1].Cast.DurationSecond));
        });

        ushort[] debuffsW3 = [StatusId.BeyondDeath, StatusId.AllaganField];
        AtKs(51.67f, () =>
        {
            ks.Wave3.ForEach((i, c) => c.AddStatus(debuffsW3[i % 2], 15f));
            ks.Wave3.ForEach((i, c) => c.AddStatus(ks.Wounds[i] ? StatusId.WhiteWound : StatusId.BlackWound));
        });
        AtKs(66.64f, () => party.ForEachActive(c => c.RemoveStatus(StatusId.WhiteWound)));
        AtKs(66.64f, () => party.ForEachActive(c => c.RemoveStatus(StatusId.BlackWound)));
    }

    private void ScheduleAccelerationBomb()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (ks.BombFor(role) is not { } spec) continue;
            Vector3? before = null;
            AtKs(spec.ResolveKs - 0.25f, () => before = party.Get(role)?.Position);
            AtKs(spec.ResolveKs, () => ResolveAccelerationBomb(role, spec.IsTrue, before));
        }
    }

    internal bool PrepareForStillness(SimCharacter actor) =>
        actor is ISimPartyMember seat && actor.FindStatus(StatusId.AccelerationBomb) is { RemainingTime: > 0f and <= 4f }
        && party.IsBotDriven(actor) && ks.BombFor(seat.Role) is { IsTrue: true };

    private void ResolveAccelerationBomb(PartyRole role, bool real, Vector3? before)
    {
        var member = party.Get(role);
        if (member == null || !member.IsAlive()) return;
        var acting = member switch
        {
            SimPlayer player => player.IsActing,
            SimNpc npc when party.IsBotDriven(member) => npc.Casting.IsBusy || npc.Proxy?.IsCasting == true ||
                before is { } start && Vector3.DistanceSquared(start, npc.Position) > 0.0001f,
            SimNpc remote => remote.OwnerActing || remote.Casting.IsBusy,
            _ => member.Casting.IsBusy,
        };
        var failed = real ? acting : !acting;
        if (failed)
            helpers.Cast(neoExdeath, UmadActions.DeathBomb, member);
    }

    internal static uint FieldDamage(bool real, uint taken) => real
        ? Math.Min(taken, 999_999u) * 10u
        : (66_999u - Math.Min(taken, 66_999u)) * 10u;

    public void OnStatusLost(StatusLost lost)
    {
        if (ks.Wave3True && lost.StatusId == StatusId.BeyondDeath && lost.Reason == StatusLossReason.Expired)
            lost.Holder.DieOfStatus(lost.StatusId, "not cleansed");
        else if (lost.StatusId == StatusId.AllaganField && lost.Reason != StatusLossReason.Removed)
        {
            fieldDamage.Remove(lost.Holder, out var taken);
            var wipe = lost.Reason == StatusLossReason.Died;
            var amount = FieldDamage(ks.Wave3True, taken);
            DetonateAllaganField(lost.Holder, wipe ? UmadActions.DeathSurgeWipe :
                UmadActions.DeathSurge with { Effects = [new FieldSurge(amount)] });
        }
    }

    private void DetonateAllaganField(SimCharacter holder, EnemyAction surge)
    {
        if (holder is not ISimPartyMember member || !ks.Wave3.List.Contains(member.Role)) return;
        var at = new Placement(holder.Position, 0f);
        world.Events.Add(0.1f, () => helpers.Cast(neoExdeath, surge, at: at));
    }

    private static EnemyAction DeathElement(bool bolt, bool stack) => (bolt, stack) switch
    {
        (true, true) => UmadActions.DeathBoltStack,
        (true, false) => UmadActions.DeathBoltSpread,
        (false, true) => UmadActions.DeathWaveStack,
        (false, false) => UmadActions.DeathWaveSpread,
    };

    private static EnemyAction DeathShriek(bool real) => real ? UmadActions.DeathShriekLookAway : UmadActions.DeathShriekLookAt;

    public void Tick(float delta, float elapsed)
    {
    }
}
