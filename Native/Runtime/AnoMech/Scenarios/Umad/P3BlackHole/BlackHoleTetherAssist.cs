using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad.P3BlackHole;

internal static class BlackHoleTetherAssist
{
    // A player holding another line cannot intercept. If the intended holders
    // form a closed cycle, one free bot steps into a line to open the cycle.
    // Reuse normal movement and collision, never transfer a tether by assignment.
    internal static void Check(SimWorld world, IReadOnlyList<SimTether> lines,
        IReadOnlyDictionary<int, SimCharacter?> assignments, Func<int, SimCharacter?> member, int start)
    {
        var targets = new Dictionary<SimCharacter, SimTether>();
        foreach (var (seat, hole) in assignments)
            if (hole != null && lines.FirstOrDefault(t => t.A == hole) is { } line && member(seat) is { } player)
                targets[player] = line;
        if (member(start) is not { } first || !targets.TryGetValue(first, out var wanted)) return;
        // Don't drag somebody else's line across the next one on the way out.
        // HoldOnTo resumes the grab when the previous holder is relieved.
        if (wanted.B == first || !world.Party.IsBotDriven(first) || !first.IsAlive() ||
            !lines.Any(t => t.B == first)) return;
        first.StopMoving();
        var cycle = new List<SimCharacter>();
        var current = first;
        do
        {
            if (!world.Party.IsBotDriven(current) || !current.IsAlive() || cycle.Contains(current) ||
                !targets.TryGetValue(current, out var goal) || goal.B is not { } next) return;
            cycle.Add(current);
            current = next;
        } while (current != first);
        if (cycle.Count < 2 || assignments.Keys.Any(i => i < start && member(i) is { } p && cycle.Contains(p))) return;

        var helper = world.Party.ActiveMembers().FirstOrDefault(p => world.Party.IsBotDriven(p) &&
            !targets.ContainsKey(p) && !lines.Any(t => t.B == p) && !p.IsIntercepting);
        if (helper == null) return;
        var origin = helper.Position;
        // Free the most distant runner first; a returning holder can still be
        // on the far edge when the second set of lines appears.
        wanted = targets[cycle.MaxBy(p => (p.Position - origin).LengthSquared())!];
        foreach (var player in cycle) player.StopMoving();
        helper.Intercept(wanted, 1.3f);
        var until = world.Events.Elapsed + 3.8f;
        void Step()
        {
            if (!wanted.IsActive || world.Events.Elapsed >= until || cycle.All(p => targets[p].B == p))
            {
                if (helper.IsAlive() && world.Party.IsBotDriven(helper)) helper.MoveTo(origin);
                return;
            }
            foreach (var player in cycle)
                if (player.IsAlive() && world.Party.IsBotDriven(player) && !player.IsIntercepting && !lines.Any(t => t.B == player))
                    player.Intercept(targets[player], 2f);
            world.Events.Add(0.05f, Step);
        }
        world.Events.Add(0.05f, Step);
    }
}
