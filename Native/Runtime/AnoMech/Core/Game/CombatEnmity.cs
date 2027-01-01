using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

internal interface ILiveEnmity : IPartyEnmitySource
{
    void Damage(SimEnemy enemy, SimCharacter source, uint amount, uint action);
    void Heal(SimCharacter source, uint effective, uint nominal);
    void Shirk(SimCharacter source, SimCharacter target);
    decimal Amount(SimEnemy enemy, SimCharacter actor);
}

// One ledger per hostile actor. Ties retain the current target. A replaced
// seat or a new life cannot claim the previous occupant's balance.
internal sealed class CombatEnmity
{
    private readonly (SimCharacter? Owner, long Life, decimal Value)[] rows = new (SimCharacter?, long, decimal)[8];
    internal SimCharacter? Leader { get; private set; }
    internal decimal Read(SimCharacter? actor)
    {
        if (actor is not ISimPartyMember member || !actor.IsAlive()) return 0;
        ref var row = ref rows[(int)member.Role];
        return row.Owner == actor && row.Life == actor.LifeRevision ? row.Value : 0;
    }

    internal void Add(SimCharacter actor, decimal amount)
    {
        if (amount > 0 && actor is ISimPartyMember member && actor.IsAlive())
            rows[(int)member.Role] = (actor, actor.LifeRevision, Read(actor) + amount);
    }

    internal void Provoke(SimCharacter actor, decimal bonus, Func<SimCharacter, bool> eligible)
    {
        var highest = 0m;
        foreach (var row in rows)
            if (row.Owner != null && eligible(row.Owner)) highest = Math.Max(highest, Read(row.Owner));
        Add(actor, highest - Read(actor) + bonus);
    }

    internal void Shirk(SimCharacter source, SimCharacter target)
    {
        if (source == target || source is not ISimPartyMember seat || target is not ISimPartyMember || !target.IsAlive()) return;
        var share = Read(source) / 4m;
        if (share <= 0) return;
        rows[(int)seat.Role].Value -= share;
        Add(target, share);
    }

    internal bool Refresh(Func<SimCharacter, bool> eligible)
    {
        var next = Rank(eligible, null);
        if (Leader == next) return false;
        Leader = next;
        return true;
    }

    internal SimCharacter? Rank(Func<SimCharacter, bool> eligible, SimCharacter? exclude)
    {
        var best = Leader != null && Leader != exclude && Read(Leader) > 0 && eligible(Leader) ? Leader : null;
        var highest = Read(best);
        foreach (var row in rows)
        {
            if (row.Owner == null || row.Owner == exclude || Read(row.Owner) <= highest || !eligible(row.Owner)) continue;
            highest = row.Value;
            best = row.Owner;
        }
        return best;
    }
}
