using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;

namespace AnoMech.Scenarios.Umad.P5Full;

public sealed class UmadP5FullState
{
    private static readonly PartyRole[] NonTankRoles =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    public float PreTargetableSec { get; }
    public UmadP5FloodState Flood { get; }
    public UmadP5CelestriadState Celestriad { get; }
    public UmadP5ExaflaresState Exaflares { get; }

    public IReadOnlyList<PartyRole> Orchestra1Wave1Holy { get; }

    public IReadOnlyList<PartyRole> Orchestra2Wave1Holy { get; }

    internal UmadForsakenState Forsaken { get; }
    internal int ForsakenBaits { get; set; }
    internal int ForsakenStacksResolved { get; set; }

    public IReadOnlyList<PartyRole> ForsakenStackTargets { get; }

    public UmadP5FullState(SimWorld world, UmadP5FullStateOverrides overrides, float preTargetableSec)
    {
        PreTargetableSec = preTargetableSec;
        Flood = new UmadP5FloodState(world.Rng, overrides.Flood);
        if (overrides.Celestriad.Debuff[world.Party.PlayerRole] is { } mine) overrides.Celestriad.Debuff.Mine = mine;
        Celestriad = new UmadP5CelestriadState(world.Rng, world.Party, overrides.Celestriad, continuous: true);
        Exaflares = new UmadP5ExaflaresState(world.Rng, overrides.Exaflares);

        var orch1 = world.Rng.Shuffle(NonTankRoles).Take(3).ToList();
        if (overrides.Orchestra1PlayerWave1Holy is { } wantHoly && !world.Party.PlayerRole.IsTank())
        {
            var has = orch1.Contains(world.Party.PlayerRole);
            if (wantHoly && !has)
                orch1[0] = world.Party.PlayerRole;
            else if (!wantHoly && has)
            {
                var replacement = NonTankRoles.First(r => r != world.Party.PlayerRole && !orch1.Contains(r));
                orch1[orch1.IndexOf(world.Party.PlayerRole)] = replacement;
            }
        }
        Orchestra1Wave1Holy = overrides.HolySeats ?? orch1.ToArray();

        Orchestra2Wave1Holy = world.Rng.Shuffle(NonTankRoles).Take(3).ToArray();

        Forsaken = new(world.Rng.Fork("Umad.P5.Forsaken"));
        ForsakenStackTargets =
        [
            world.Rng.NextRole(),
            world.Rng.NextRole(),
            world.Rng.NextRole(),
            world.Rng.NextRole(),
        ];
    }
}
