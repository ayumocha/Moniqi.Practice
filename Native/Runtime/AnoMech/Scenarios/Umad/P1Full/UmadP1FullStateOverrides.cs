using AnoMech.Scenarios.Umad.P1GravenImage1;
using AnoMech.Scenarios.Umad.P1GravenImage2;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;

namespace AnoMech.Scenarios.Umad.P1Full;

public enum P1TankBusterTarget
{
    Mt = 0,
    St = 1,
}

public sealed class UmadP1FullStateOverrides
{
    public P1TankBusterTarget FirstViciousDestruction { get; set; } = P1TankBusterTarget.Mt;
    public P1TankBusterTarget FirstOverdrive { get; set; } = P1TankBusterTarget.St;
    public bool PropsBindDirector { get; set; } = true;
    public UmadP1GravenImage1StateOverrides Gi1 { get; } = new();
    public UmadP1GravenImage2StateOverrides Gi2 { get; } = new();
    public UmadP1TeleTrouncingStateOverrides Gi3 { get; } = new();
}
