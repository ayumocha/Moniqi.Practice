using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P1GravenImage1;
using AnoMech.Scenarios.Umad.P1GravenImage2;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;

namespace AnoMech.Scenarios.Umad.P1Full;

public sealed class UmadP1FullState
{
    public PartyRole Vicious1Tank { get; }
    public PartyRole Vicious2Tank { get; }
    public PartyRole Overdrive1Tank { get; }
    public PartyRole Overdrive2Tank { get; }
    internal bool EarlyImmunity { get; }
    public UmadP1GravenImage1State Gi1 { get; }
    public UmadP1GravenImage2State Gi2 { get; }
    public UmadP1TeleTrouncingState Gi3 { get; }

    public UmadP1FullState(Rng rng, UmadP1FullStateOverrides overrides, bool earlyImmunity = false)
    {
        // When both seats are delegated, a long immunity recast may require the
        // opener instead of the last Hyperdrive to be ready for P3's first pair.
        EarlyImmunity = earlyImmunity;
        Vicious1Tank = overrides.FirstViciousDestruction == P1TankBusterTarget.Mt ? PartyRole.MainTank : PartyRole.OffTank;
        Vicious2Tank = earlyImmunity ? Vicious1Tank :
            Vicious1Tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        Overdrive1Tank = overrides.FirstOverdrive == P1TankBusterTarget.Mt ? PartyRole.MainTank : PartyRole.OffTank;
        Overdrive2Tank = earlyImmunity ? Overdrive1Tank :
            Overdrive1Tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        Gi1 = new UmadP1GravenImage1State(rng, overrides.Gi1);
        var gi2Overrides = new UmadP1GravenImage2StateOverrides
        {
            R1DpsGetsGravity = overrides.Gi2.R1DpsGetsGravity,
            IceDiagonalB = overrides.Gi2.IceDiagonalB,
            IceIsLie = overrides.Gi2.IceIsLie,
            R2DpsGetsGravity = overrides.Gi2.R2DpsGetsGravity,
            Cleave1EastUnsafe = overrides.Gi2.Cleave1EastUnsafe,
            Cleave2EastUnsafe = overrides.Gi2.Cleave2EastUnsafe,
            Trap2Support = overrides.Gi2.Trap2Support ?? PickDifferent(rng, UmadP1GravenImage2State.SupportRoles, Gi1.Trap1Support),
            Trap2Dps = overrides.Gi2.Trap2Dps ?? PickDifferent(rng, UmadP1GravenImage2State.DpsRoles, Gi1.Trap1Dps),
        };
        Gi2 = new UmadP1GravenImage2State(rng, gi2Overrides);
        var gi3Overrides = new UmadP1TeleTrouncingStateOverrides
        {
            DpsGetsDifferent = overrides.Gi3.DpsGetsDifferent,
            DpsGetsConfused = overrides.Gi3.DpsGetsConfused,
            MatchingDirections = overrides.Gi3.MatchingDirections,
            DifferentCycleRoles = overrides.Gi3.DifferentCycleRoles,
            DifferentPolarity = overrides.Gi3.DifferentPolarity,
            ConfettiStackSupport = overrides.Gi3.ConfettiStackSupport ?? PickDifferent(rng, UmadP1GravenImage2State.SupportRoles, Gi2.Trap2Support),
            ConfettiStackDps = overrides.Gi3.ConfettiStackDps ?? PickDifferent(rng, UmadP1GravenImage2State.DpsRoles, Gi2.Trap2Dps),
            GazeInverted = overrides.Gi3.GazeInverted,
            FireIsStack = overrides.Gi3.FireIsStack,
            FireIsLie = overrides.Gi3.FireIsLie,
            FireStackSupport = overrides.Gi3.FireStackSupport,
            FireStackDps = overrides.Gi3.FireStackDps,
            ThunderIsLie = overrides.Gi3.ThunderIsLie,
            ThunderOrientationFlipped = overrides.Gi3.ThunderOrientationFlipped,
            ThunderRealOffset = overrides.Gi3.ThunderRealOffset,
            PropsBindDirector = overrides.PropsBindDirector,
        };
        Gi3 = new UmadP1TeleTrouncingState(rng, gi3Overrides);
    }

    private static PartyRole PickDifferent(Rng rng, PartyRole[] pool, PartyRole excluded)
    {
        var candidates = pool.Where(r => r != excluded).ToArray();
        return candidates[rng.NextInt(candidates.Length)];
    }
}
