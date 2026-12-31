using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5Full;

internal sealed class UmadForsakenState(Rng rng)
{
    internal readonly record struct Tile(byte Index, int X, int Z)
    {
        public Vector3 Ground => new(X * 13.5f, 0, Z * 13.5f);
        public bool Diagonal => X != 0 && Z != 0;
        // Keep the yellow ring inside the outer destruction grid.
        public Vector3 Yellow => Vector3.Normalize(new Vector3(X, 0, Z)) * (6.75f * float.Sqrt(2f));
    }

    internal readonly record struct Layout(Tile First, Tile Second, Vector3 Yellow);
    private static readonly Tile[] Ring =
    [
        new(0x16, 0, -1), new(0x1A, 1, -1), new(0x15, 1, 0), new(0x19, 1, 1),
        new(0x18, 0, 1), new(0x1C, -1, 1), new(0x17, -1, 0), new(0x1B, -1, -1),
    ];

    private readonly HashSet<Tile> destroyed = [];
    private int wave;

    public PartyRole PickBait(IReadOnlyList<PartyRole> living) => living[rng.Next(living.Count)];

    public Layout Snapshot(Vector3 purpleBait, Vector3 yellowBait)
    {
        // Shuffle before ranking so equal-distance tiles have a reproducible tie break.
        var order = rng.Shuffle(Ring).ToArray();
        var remaining = order.Where(tile => !destroyed.Contains(tile)).ToArray();
        var near = remaining.OrderBy(tile => Vector3.DistanceSquared(tile.Ground, purpleBait)).ToArray();
        var first = near.First(tile => tile.Diagonal == (wave < 2));
        var second = wave switch
        {
            0 => new Tile(0x14, 0, 0),
            1 => remaining.First(tile => tile.Diagonal && tile != first),
            2 => remaining.Single(tile => tile.Diagonal),
            _ => near.Last(tile => !tile.Diagonal && tile != first),
        };
        var yellow = order.OrderBy(tile => Vector3.DistanceSquared(tile.Yellow, yellowBait)).ToArray();
        var point = yellow[0];
        if (!point.Diagonal && (point == first || point == second))
            point = yellow.First(tile => tile.Diagonal);
        destroyed.Add(first);
        destroyed.Add(second);
        wave++;
        return new(first, second, point.Yellow);
    }
}
