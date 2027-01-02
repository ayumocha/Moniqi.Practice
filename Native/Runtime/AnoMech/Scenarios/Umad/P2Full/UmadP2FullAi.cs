using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P2Forsaken;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P2Full;

public sealed class UmadP2FullAi : IScenarioAi<UmadP2FullState>
{
    public string Name => "CN PF Full P2 (鸟野一套: 2222混优闲固 原版)";

    private const float ForsakenOffset = UmadP2FullScenario.ForsakenOffset;
    private const float PastMeleeFromCenter = 8.2f;
    private const float FutureMeleeFromCenter = 8.4f;

    private static readonly Vector2?[] ForsakenOddCoords =
    [
        new(7.2f, -5.2f),
        new(5.8f, -8.9f),
        new(-8.4f, -3.5f),
        new(-2.6f, -7.2f),
        new(5.8f, -11.1f),
        new(10.0f, -4.5f),
        new(-9.0f, -2.0f),
        new(-10.2f, -3.5f),
    ];

    private static readonly Vector2?[] ForsakenEvenCoords =
    [
        new(9.3f, -6.2f),
        new(8.3f, -8.3f),
        new(-3.7f, -8.3f),
        new(-8.8f, -4.1f),
        new(3.6f, -1.8f),
        new(1.7f, 4.9f),
        new(-4.1f, 3.6f),
        new(-2.6f, -2.4f),
    ];

    private UmadP2ForsakenState fs = null!;
    private IReadOnlyList<PartyRole> alphaPassive = [];
    private IReadOnlyList<PartyRole> betaPassive = [];
    private List<PartyRole> alpha = [];
    private List<PartyRole> beta = [];
    private readonly (int Round, int Rank)[] soaked = new (int, int)[8];
    private int enteringEven = -1;

    public void Run(UmadP2FullState state, SimWorld w)
        => Run(state, w, 0f, float.MaxValue);

    internal void Run(UmadP2FullState state, SimWorld w, float timeShift, float endFightTime)
    {
        fs = state.Forsaken;
        Array.Clear(soaked);
        Array.Clear(TowerPlans);
        enteringEven = -1;
        var ai = new AiManager(w);
        InitForsakenGroups();

        void Move(float fightTime, Func<IAiMove> move, float jitter = 0f, bool sprint = false, bool precise = false)
        {
            if (timeShift > 0f && (fightTime < timeShift || fightTime > endFightTime)) return;
            ai.Move(MathF.Max(0.1f, fightTime - timeShift), move, jitter: jitter, sprint: sprint, precise: precise);
        }

        if (timeShift > 0f)
            ai.Move(0.15f, PostEmbraceResetSpots, jitter: 0.2f);

        Move(0.1f, PreForsakenOpenerSpots, jitter: 0.2f);
        Move(7.4f, () => UltimateEmbraceSpots(state.FirstUltimateEmbrace), jitter: 0.15f);
        Move(13.0f, PostEmbraceResetSpots, jitter: 0.2f);

        var tf = ForsakenOffset;
        Move(tf + 1.0f, ForsakenInitialLineup);
        Move(tf + 11.30f, TowerPositions(0), jitter: 0f);
        Move(tf + 23.60f, TowerPositions(1), jitter: 0f, precise: true);
        Move(tf + 33.60f, AllThingsEndsBait(0, 2), sprint: fs.EndAttacks[0] == EndAttack.FuturesEnd);
        Move(tf + 38.75f, TowerPositions(2), jitter: 0f, sprint: fs.EndAttacks[0] == EndAttack.FuturesEnd);
        Move(tf + 44.65f, TowerPositions(3), jitter: 0f, precise: true);
        Move(tf + 54.65f, AllThingsEndsBait(1, 4), sprint: fs.EndAttacks[1] == EndAttack.FuturesEnd);
        Move(tf + 59.90f, TowerPositions(4), jitter: 0f, sprint: fs.EndAttacks[1] == EndAttack.FuturesEnd);
        Move(tf + 65.70f, TowerPositions(5), jitter: 0f, precise: true);
        Move(tf + 75.70f, AllThingsEndsBait(2, 6), sprint: fs.EndAttacks[2] == EndAttack.FuturesEnd);
        Move(tf + 80.90f, TowerPositions(6), jitter: 0f, sprint: fs.EndAttacks[2] == EndAttack.FuturesEnd);
        Move(tf + 86.75f, TowerPositions(7), jitter: 0f, precise: true);
        Move(tf + 96.75f, GatherAtA());
        Move(tf + 101.90f, LastEndBaitAtA(), sprint: fs.EndAttacks[3] == EndAttack.FuturesEnd);

        Move(134.5f, PostEmbraceResetSpots, jitter: 0.2f);
        Move(148.4f, () => FirstWingsSafeSpots(state), jitter: 0.15f);
        Move(152.4f, TrineCenterWaitSpots, jitter: 0.15f);
        var spots = TrineSpots(state.TrineWave1Indices, state.TrineWave2Index, state.TrineCenterIsRight);
        Move(158.05f, () => AiMove.Create(spots.Entry, spots.Far, spots.Party, spots.Party,
            spots.Party, spots.Party, spots.Party, spots.Party).NaturalOrder(), sprint: true, precise: true);
        if (spots.Entry != spots.Near)
            Move(TrineAdjustTime, () => AiMove.Single(PartyRole.MainTank, spots.Near), precise: true);
        Move(163.0f, () => UltimateEmbraceSpots(state.SecondUltimateEmbrace), jitter: 0.15f);
        Move(174.0f, StormRaidwideStackSpots, jitter: 0.2f);
    }

    private static bool IsMeleeRole(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private void InitForsakenGroups()
    {
        var stacks = fs.Lockons
            .Where(pair => pair.Value == LockonId.ForsakenStack)
            .Select(pair => pair.Key)
            .ToList();
        var supportPair = (PartyRole)(((int)stacks[0] + 2) % 4);
        var dpsPair = (PartyRole)((((int)stacks[1] - 2) % 4) + 4);
        alpha = [stacks[0], stacks[1], supportPair, dpsPair];
        alpha.Sort();
        beta = Enum.GetValues<PartyRole>()
            .Where(role => !alpha.Contains(role))
            .ToList();
        // Passive slot order in ForsakenOddCoords/ForsakenEvenCoords[4..7] is [Healer, Tank, Melee, Ranged].
        alphaPassive = [alpha[1], alpha[0], alpha[2], alpha[3]];
        betaPassive = [beta[1], beta[0], beta[2], beta[3]];
    }

    private PartyRole[] SelectActiveRoles(int towerId, params uint[] expectedMechanics)
    {
        var array = towerId is < 3 or 7 ? alpha : beta;
        var used = new HashSet<PartyRole>();
        var result = new PartyRole[expectedMechanics.Length];
        for (var idx = 0; idx < expectedMechanics.Length; idx++)
        {
            var mechanic = expectedMechanics[idx];
            var found = false;
            foreach (var role in array)
            {
                if (!used.Contains(role) && fs.Lockons[role] == mechanic)
                {
                    result[idx] = role;
                    used.Add(role);
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                foreach (var role in array)
                {
                    if (!used.Contains(role))
                    {
                        result[idx] = role;
                        used.Add(role);
                        break;
                    }
                }
            }
        }
        return result;
    }

    private PartyRole PassiveRole(int towerId, int order)
    {
        var array = towerId is < 3 or 7 ? betaPassive : alphaPassive;
        return array[order];
    }

    // Preserve the actual assignment before tower hits change the next round's lockons.
    internal IAiMove?[] TowerPlans { get; } = new IAiMove?[UmadP2ForsakenState.TowerRounds];

    private Func<IAiMove> TowerPositions(int i)
        => () => TowerPlans[i] = i % 2 == 1 ? EvenTower(i) : OddTower(i);

    private IAiMove OddTower(int i)
    {
        var active = SelectActiveRoles(
            i,
            LockonId.ForsakenStack,
            LockonId.ForsakenCone,
            LockonId.ForsakenStack,
            LockonId.ForsakenChariot);
        var leftStack = active[0];
        var cone = active[1];
        var rightStack = active[2];
        var chariot = active[3];
        var left = soaked[(int)leftStack];
        var right = soaked[(int)rightStack];
        if (i == 0 ? leftStack.IsDps() != cone.IsDps()
                   : left.Round == i - 1 && right.Round == i - 1 && left.Rank > right.Rank)
            (leftStack, rightStack) = (rightStack, leftStack);

        return AiMove.Create(ForsakenOddCoords)
            .Assignments([
                leftStack,
                cone,
                rightStack,
                chariot,
                PassiveRole(i, 0),
                PassiveRole(i, 1),
                PassiveRole(i, 2),
                PassiveRole(i, 3),
            ])
            .ApplyPositions(fs.NewNorthAt(i).Apply);
    }

    private IAiMove EvenTower(int i)
    {
        var active = SelectActiveRoles(
            i,
            LockonId.ForsakenCone,
            LockonId.ForsakenCone,
            LockonId.ForsakenChariot,
            LockonId.ForsakenChariot);
        var fanLeft = active[0];
        var fanRight = active[1];
        var spreadLeft = active[2];
        var spreadRight = active[3];
        enteringEven = i;
        if (i == 1)
        {
            if (!IsMeleeRole(fanLeft) && IsMeleeRole(fanRight))
                (fanLeft, fanRight) = (fanRight, fanLeft);
            if (IsMeleeRole(spreadLeft) && !IsMeleeRole(spreadRight))
                (spreadLeft, spreadRight) = (spreadRight, spreadLeft);
        }
        return AiMove.Create(ForsakenEvenCoords)
            .Assignments([
                fanLeft,
                fanRight,
                spreadLeft,
                spreadRight,
                PassiveRole(i, 0),
                PassiveRole(i, 1),
                PassiveRole(i, 2),
                PassiveRole(i, 3),
            ])
            .ApplyPositions(fs.NewNorthAt(i).Apply);
    }

    internal void MakeRoomForPlayer(SimParty party)
    {
        if (enteringEven < 0 || TowerPlans[enteringEven] is not IAiRoles slots) return;
        var plan = TowerPlans[enteringEven]!;
        for (var first = 0; first < 4; first += 2)
        {
            var a = slots.RoleAt(first);
            var b = slots.RoleAt(first + 1);
            var player = party.Get(a);
            var bot = party.Get(b);
            if (player == null || bot == null) continue;
            if (party.IsBotSeat(player)) (player, bot, a, b) = (bot, player, b, a);
            if (party.IsBotDriven(player) || !party.IsBotSeat(bot) || !party.IsBotDriven(bot) || !player.IsAlive() || !bot.IsAlive()) continue;
            var at = new Vector2(player.Position.X, player.Position.Z);
            var own = plan[(int)a]!.Value;
            var other = plan[(int)b]!.Value;
            var center = fs.NewNorthAt(enteringEven).Rotate(first == 0 ? 1 : -1).Apply(new Vector3(0, 0, -8));
            if (Vector3.DistanceSquared(player.Position, center) > 16 ||
                Vector2.Distance(at, other) + .3f >= Vector2.Distance(at, own)) continue;
            slots.ByRole(a, b);
            bot.MovePreciselyTo(new Vector3(own.X, 0, own.Y));
        }
    }

    internal void RecordEvenTower(int round, int tower, IReadOnlyList<SimCharacter> hits)
    {
        enteringEven = -1;
        if (hits.Count != 2) return;
        var leftAxis = fs.NewNorthAt(round).Apply(Vector3.UnitX);
        var a = ((ISimPartyMember)hits[0]).Role;
        var b = ((ISimPartyMember)hits[1]).Role;
        if (Vector3.Dot(hits[0].Position - hits[1].Position, leftAxis) < 0)
            (a, b) = (b, a);
        var first = tower == 1 ? 0 : 2;
        soaked[(int)a] = (round, first);
        soaked[(int)b] = (round, first + 1);
        if (TowerPlans[round] is IAiRoles slots && slots.RoleAt(first) == b && slots.RoleAt(first + 1) == a)
            slots.ByRole(a, b);
    }

    private Func<IAiMove> AllThingsEndsBait(int i, int northIndex)
    {
        var distance = fs.EndAttacks[i] == EndAttack.PastsEnd ? -PastMeleeFromCenter : FutureMeleeFromCenter;
        return () => AiMove.All(new(0f, distance))
            .ApplyPositions(fs.NewNorthAt(northIndex).Apply);
    }

    private Func<IAiMove> GatherAtA()
        => () => AiMove.All(new(0f, -PastMeleeFromCenter))
            .ApplyPositions(Direction.N.Apply);

    private Func<IAiMove> LastEndBaitAtA()
    {
        var distance = fs.EndAttacks[3] == EndAttack.PastsEnd ? -PastMeleeFromCenter : FutureMeleeFromCenter;
        return () => AiMove.All(new(0f, distance))
            .ApplyPositions(Direction.N.Apply);
    }

    private static IAiMove ForsakenInitialLineup() => AiMove.Create(
        new(-2.5f, -2.5f),
        new(-2.5f, 2.5f),
        new(-7.5f, -2.5f),
        new(-7.5f, 2.5f),
        new(2.5f, -2.5f),
        new(2.5f, 2.5f),
        new(7.5f, -2.5f),
        new(7.5f, 2.5f));

    private static IAiMove PreForsakenOpenerSpots()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = new Vector2(0f, -6.0f);
        coords[(int)PartyRole.OffTank] = new Vector2(-1.5f, -5.5f);
        coords[(int)PartyRole.RegenHealer] = new Vector2(-1.5f, 6.0f);
        coords[(int)PartyRole.ShieldHealer] = new Vector2(1.5f, 6.0f);
        coords[(int)PartyRole.MeleeDpsA] = new Vector2(-1.8f, 4.8f);
        coords[(int)PartyRole.MeleeDpsB] = new Vector2(1.8f, 4.8f);
        coords[(int)PartyRole.PhysRangedDps] = new Vector2(3.2f, 6.0f);
        coords[(int)PartyRole.CasterDps] = new Vector2(-3.2f, 6.0f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove UltimateEmbraceSpots(UltimateEmbraceMode mode)
    {
        var coords = new Vector2?[8];
        if (mode == UltimateEmbraceMode.MtSolo)
        {
            coords[(int)PartyRole.MainTank] = new Vector2(0f, -6.2f);
            coords[(int)PartyRole.OffTank] = new Vector2(-1.8f, 4.5f);
        }
        else if (mode == UltimateEmbraceMode.StSolo)
        {
            coords[(int)PartyRole.MainTank] = new Vector2(-1.8f, 4.5f);
            coords[(int)PartyRole.OffTank] = new Vector2(0f, -6.2f);
        }
        else
        {
            coords[(int)PartyRole.MainTank] = new Vector2(-0.6f, -6.2f);
            coords[(int)PartyRole.OffTank] = new Vector2(0.6f, -6.2f);
        }
        coords[(int)PartyRole.RegenHealer] = new Vector2(-1.5f, 5.8f);
        coords[(int)PartyRole.ShieldHealer] = new Vector2(1.5f, 5.8f);
        coords[(int)PartyRole.MeleeDpsA] = new Vector2(-1.6f, 4.6f);
        coords[(int)PartyRole.MeleeDpsB] = new Vector2(1.6f, 4.6f);
        coords[(int)PartyRole.PhysRangedDps] = new Vector2(2.8f, 5.8f);
        coords[(int)PartyRole.CasterDps] = new Vector2(-2.8f, 5.8f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove PostEmbraceResetSpots()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = new Vector2(0f, -5.5f);
        coords[(int)PartyRole.OffTank] = new Vector2(-1.8f, 4.5f);
        coords[(int)PartyRole.RegenHealer] = new Vector2(-1.2f, 5.2f);
        coords[(int)PartyRole.ShieldHealer] = new Vector2(1.2f, 5.2f);
        coords[(int)PartyRole.MeleeDpsA] = new Vector2(-1.5f, 4.2f);
        coords[(int)PartyRole.MeleeDpsB] = new Vector2(1.5f, 4.2f);
        coords[(int)PartyRole.PhysRangedDps] = new Vector2(2.4f, 5.2f);
        coords[(int)PartyRole.CasterDps] = new Vector2(-2.4f, 5.2f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove FirstWingsSafeSpots(UmadP2FullState state)
    {
        var sx = state.FirstWingsEastUnsafe ? -2.4f : 2.4f;
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = new Vector2(sx, -3.5f);
        coords[(int)PartyRole.OffTank] = new Vector2(sx, -1.5f);
        coords[(int)PartyRole.RegenHealer] = new Vector2(sx, 2.0f);
        coords[(int)PartyRole.ShieldHealer] = new Vector2(sx, 2.6f);
        coords[(int)PartyRole.MeleeDpsA] = new Vector2(sx, 0.8f);
        coords[(int)PartyRole.MeleeDpsB] = new Vector2(sx, 1.4f);
        coords[(int)PartyRole.PhysRangedDps] = new Vector2(sx, 3.0f);
        coords[(int)PartyRole.CasterDps] = new Vector2(sx, 3.4f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove TrineCenterWaitSpots()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = new Vector2(0f, -1.2f);
        coords[(int)PartyRole.OffTank] = new Vector2(-1.2f, 0f);
        coords[(int)PartyRole.RegenHealer] = new Vector2(0.8f, 0.8f);
        coords[(int)PartyRole.ShieldHealer] = new Vector2(-0.8f, 0.8f);
        coords[(int)PartyRole.MeleeDpsA] = new Vector2(0.8f, -0.6f);
        coords[(int)PartyRole.MeleeDpsB] = new Vector2(-0.8f, -0.6f);
        coords[(int)PartyRole.PhysRangedDps] = new Vector2(1.2f, 0f);
        coords[(int)PartyRole.CasterDps] = new Vector2(0f, 1.2f);
        return AiMove.Create(coords).NaturalOrder();
    }

    internal const float TrineAdjustTime = 160.10f;

    internal static (Vector2 Entry, Vector2 Near, Vector2 Far, Vector2 Party) TrineSpots(
        int[] first, int second, bool centerRight)
    {
        var (party, tank) = UmadP2FullState.PickTrineSafePair(first);
        var side = centerRight == (tank % 2 == 0) ? 1 : -1;
        var adjacent = (tank + side + 6) % 6;
        var openAfterSecond = adjacent == second || first.Contains(adjacent) && adjacent != party;
        var inner = Spot(tank, side * 19, 9.2f);
        var near = openAfterSecond ? Spot(tank, side * 30, 9.2f) : inner;
        return (adjacent == second ? inner : near, near, Spot(tank, 6, 18.9f), Spot(party, 5, 14f));

        static Vector2 Spot(int sector, int offset, float radius)
        {
            var angle = (sector * 60 + offset) * MathF.PI / 180f;
            return new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * radius;
        }
    }

    private static IAiMove StormRaidwideStackSpots()
    {
        var coords = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>())
            coords[(int)role] = new Vector2(0f, 1.0f);
        return AiMove.Create(coords).NaturalOrder();
    }
}
