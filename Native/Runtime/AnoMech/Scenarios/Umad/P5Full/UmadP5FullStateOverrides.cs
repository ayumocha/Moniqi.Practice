using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;

namespace AnoMech.Scenarios.Umad.P5Full;

public sealed class UmadP5FullStateOverrides
{
    public UmadP5FloodStateOverrides Flood { get; } = new();
    public UmadP5CelestriadStateOverrides Celestriad { get; } = new();
    public UmadP5ExaflaresStateOverrides Exaflares { get; } = new();
    internal Core.Game.Party.PartyRole[]? HolySeats { get; set; }
    public bool? Orchestra1PlayerWave1Holy { get; set; }
}
