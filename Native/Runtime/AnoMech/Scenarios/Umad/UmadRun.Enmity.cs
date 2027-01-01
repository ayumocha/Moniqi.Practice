using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Combat;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3Full;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad;

internal sealed partial class UmadRun : ILiveEnmity
{
    private sealed class TankActions
    {
        internal float ProvokeAt, ShirkAt, ToggleAt;
        internal bool Stance;
    }

    private sealed class BossThreat(Func<SimCharacter, bool> eligible)
    {
        internal readonly Func<SimCharacter, bool> CanTarget = eligible;
        internal readonly CombatEnmity Table = new();
        internal PartyRole Planned;
        internal float? UnsafeSince;
        internal bool Engaged;
    }

    private readonly Dictionary<SimEnemy, BossThreat> threat = [];
    private readonly Dictionary<SimCharacter, TankActions> tankActions = [];
    private readonly List<string> threatReview = [];
    internal string[] ThreatReview => threatReview.ToArray();
    private float Clock => world.Events.Elapsed;

    private void Note(SimEnemy enemy, string message)
    {
        var boss = Stage == 3 ? enemy == DamageTargets[0] ? " 卡奥斯" : " 艾克斯迪司" : "";
        var row = $"P{Stage}{boss} {Math.Max(0, Clock - phaseStart):F2}s  {message}";
        if (threatReview.Count == 80) threatReview.RemoveAt(0);
        threatReview.Add(row);
        DiagnosticLog.Info($"[Umad.Threat] {row}");
    }

    private static string Seat(SimCharacter? actor) => (actor as ISimPartyMember)?.Role switch
    {
        PartyRole.MainTank => "MT", PartyRole.OffTank => "ST", PartyRole.RegenHealer => "H1",
        PartyRole.ShieldHealer => "H2", PartyRole.MeleeDpsA => "D1", PartyRole.MeleeDpsB => "D2",
        PartyRole.PhysRangedDps => "D3", PartyRole.CasterDps => "D4", _ => "无"
    };

    private TankActions Actions(SimCharacter actor)
        => tankActions.TryGetValue(actor, out var state) ? state : tankActions[actor] = new();

    private bool Owned(SimCharacter actor) => actor is ISimPartyMember seat && actor.IsAlive() &&
        world.Party.Get(seat.Role) == actor;

    private bool Eligible(SimEnemy boss, SimCharacter actor) => Owned(actor) &&
        (!boss.HasStatus(StatusId.EpicVillain) || actor.HasStatus(StatusId.EpicHero)) &&
        (!boss.HasStatus(StatusId.FatedVillain) || actor.HasStatus(StatusId.FatedHero));

    // Keep the rest of the party's balances for a double KO. Never let
    // those balances affect a living tank's position, second hit or Provoke.
    private bool CanLead(SimEnemy boss, SimCharacter actor)
    {
        if (!Eligible(boss, actor)) return false;
        if (actor is ISimPartyMember seat && seat.Role.IsTank()) return true;
        bool Available(PartyRole role) => world.Party.Get(role) is { } tank && Eligible(boss, tank);
        return !Available(PartyRole.MainTank) && !Available(PartyRole.OffTank);
    }

    private bool Stance(SimCharacter actor)
    {
        if (actor is not ISimPartyMember seat || !seat.Role.IsTank()) return false;
        if (world.Party.IsBotDriven(actor)) return Actions(actor).Stance;
        ushort id = actor.Proxy?.ClassJob switch { 19 => 79, 21 => 91, 32 => 743, 37 => 1833, _ => 0 };
        return id != 0 && actor.FindStatus(id, actor.GameObjectId) != null;
    }

    private void Toggle(SimCharacter tank, bool on)
    {
        if (!world.Party.IsBotDriven(tank)) return;
        var state = Actions(tank);
        if (state.Stance == on || Clock < state.ToggleAt) return;
        state.Stance = on;
        state.ToggleAt = Clock + (on ? 1 : 2);
    }

    private void StartThreat(IUmadStage stage)
    {
        threat.Clear();
        foreach (var boss in DamageTargets)
        {
            var opener = stage is UmadP3FullScenario twins ? twins.AssignedTank(boss) :
                (stage as IUmadTankTarget)?.Lead ?? PartyRole.MainTank;
            var entry = threat[boss] = new(a => CanLead(boss, a)) { Planned = opener };
            foreach (var role in new[] { PartyRole.MainTank, PartyRole.OffTank })
            {
                if (world.Party.Get(role) is not { } tank || !tank.IsAlive()) continue;
                Toggle(tank, Stage == 3 || role == opener);
                // A drill skips the preceding attacks. Seed a finite, overtaken balance
                // only for the skipped section, never for a normal pull.
                if (stage.IsDrillSlice && stage.DrillSpec.ShiftSeconds > 0 && (Stage != 3 || role == opener))
                {
                    entry.Engaged = true;
                    entry.Table.Add(tank, role == opener ? 3000000m : 1500000m);
                }
            }
            if (entry.Engaged) Refresh(boss, entry, "分段起练");
        }
    }

    SimCharacter? IPartyEnmitySource.EnmityHolder(SimEnemy enemy)
        => PartyEngaged && threat.TryGetValue(enemy, out var state) && state.Table.Leader is { } lead &&
           state.Table.Read(lead) > 0 && state.CanTarget(lead) ? lead : null;

    decimal ILiveEnmity.Amount(SimEnemy enemy, SimCharacter actor) =>
        threat.TryGetValue(enemy, out var state) && state.CanTarget(actor) ? state.Table.Read(actor) : 0;

    private void Refresh(SimEnemy boss, BossThreat entry, string reason)
    {
        var previous = entry.Table.Leader;
        if (!entry.Table.Refresh(entry.CanTarget)) return;
        var lead = entry.Table.Leader;
        if (lead is ISimPartyMember member && phase is IUmadTankTarget tank)
            tank.SetLead(member.Role);
        else
        {
            boss.SetTarget(lead, follow: false);
            if (phase is UmadP3FullScenario twins) twins.Retarget(boss, lead);
            if (Stage == 1 && lead == null) boss.KeepFacing(null);
        }
        Note(boss, $"{reason} · 一仇 {Seat(previous)} → {Seat(lead)}");
    }

    // The owning client has already applied the practice multiplier. A room
    // settles peer hits on its host with the same settings as the sender.
    private CombatAiBonus ThreatBonus(SimCharacter source)
    {
        if (!world.Party.IsBotDriven(source) || Plugin.Game is not { } game || game.World != world) return default;
        if (game.Mode == SessionMode.Local) return new(Plugin.Config.UmadDamage, Plugin.Config.UmadHealing);
        return Plugin.Multiplayer is { InSession: true } room && room.Session.AiBonuses is { } shared
            ? new(shared.damagePercent, shared.healingPercent) : default;
    }

    // Invert the integer truncation in CombatAiBonus.Scale without changing HP or rolls.
    private static decimal BaseAmount(uint amount, int percent) =>
        percent > 0 ? Math.Ceiling(amount * 100m / (100 + percent)) : amount;

    void ILiveEnmity.Damage(SimEnemy enemy, SimCharacter source, uint amount, uint action)
    {
        if (!PartyEngaged || amount == 0 || !threat.TryGetValue(enemy, out var entry) || !Eligible(enemy, source)) return;
        entry.Engaged = true;
        var bonus = action is 24 or 46 or 3624 or 16143 ? 5m : 1m;
        var damage = BaseAmount(amount, ThreatBonus(source).DamagePercent);
        entry.Table.Add(source, damage * bonus * (Stance(source) ? 10m : 1m));
        Refresh(enemy, entry, Stance(source) ? "盾姿攻击" : "攻击");
    }

    void ILiveEnmity.Heal(SimCharacter source, uint effective, uint nominal)
    {
        if (!PartyEngaged || effective == 0 || !Owned(source)) return;
        // Clamp after removing the bonus. A small HP deficit must not be discounted twice.
        var amount = Math.Min(effective, BaseAmount(nominal, ThreatBonus(source).HealingPercent));
        var count = 0;
        foreach (var (boss, entry) in threat)
            if (entry.Engaged && boss.IsAlive() && Eligible(boss, source)) count++;
        if (count == 0) return;
        var share = amount * (Stance(source) ? 5m : 0.5m) / count;
        foreach (var (boss, entry) in threat)
        {
            if (!entry.Engaged || !boss.IsAlive() || !Eligible(boss, source)) continue;
            entry.Table.Add(source, share);
            Refresh(boss, entry, "治疗");
        }
    }

    void ILiveEnmity.Shirk(SimCharacter source, SimCharacter target) => Transfer(source, target);

    private void Transfer(SimCharacter actor, SimCharacter target)
    {
        if (!PartyEngaged || !Owned(actor) || !Owned(target) || actor == target ||
            actor is not ISimPartyMember seat || !seat.Role.IsTank() || Clock < Actions(actor).ShirkAt) return;
        Actions(actor).ShirkAt = Clock + 120;
        foreach (var (boss, entry) in threat)
        {
            if (!boss.IsAlive() || entry.Table.Read(actor) <= 0) continue;
            entry.Table.Shirk(actor, target);
            Note(boss, $"{Seat(actor)} 退避 → {Seat(target)}");
            Refresh(boss, entry, "退避");
        }
    }

    // A neutral hit in the same gear contract converts potency to threat
    // without consuming a combat RNG roll or generating damage or a hit.
    internal static decimal ProvokeBonus(uint job, bool stance)
    {
        var gear = CombatGear100.For(job, Equipment);
        var input = new CombatHitInput(CombatHitSettlement.Level100, 1, "direct", 5000, 0, 5000, [], 1, 0, 0,
            false, false, false, false, false, false, false, 0, 0, 0, gear.Hits);
        var hit = CombatHitSettlement.Direct(CombatGear100.Numeric(gear), DirectFormula.PhysicalDamage, input, new(0, 0, 1));
        return hit.Amount * (stance ? 10m : 1m);
    }

    private void Taunt(SimEnemy boss, SimCharacter actor)
    {
        if (!PartyEngaged || !boss.IsAlive() || !boss.Targetable || !Eligible(boss, actor) ||
            actor.Proxy?.ClassJob is not (19 or 21 or 32 or 37) ||
            actor is not ISimPartyMember seat || !seat.Role.IsTank() || !threat.TryGetValue(boss, out var entry) ||
            Clock < Actions(actor).ProvokeAt) return;
        var previous = entry.Table.Leader;
        Actions(actor).ProvokeAt = Clock + 30;
        entry.Engaged = true;
        entry.Planned = seat.Role;
        entry.UnsafeSince = null;
        Toggle(actor, true);
        entry.Table.Provoke(actor, ProvokeBonus(actor.Proxy.ClassJob, Stance(actor)), entry.CanTarget);
        Note(boss, $"{Seat(actor)} 挑衅 · 盾姿{(Stance(actor) ? "开" : "关")}");
        Refresh(boss, entry, "挑衅");
        if (previous != null && previous != actor && Owned(previous) && world.Party.IsBotDriven(previous) &&
            previous is ISimPartyMember old && old.Role.IsTank() && Stage != 3)
        {
            Toggle(previous, false);
            Transfer(previous, actor);
        }
    }

    internal void PlannedSwap(SimEnemy boss, PartyRole role)
    {
        if (!threat.TryGetValue(boss, out var entry) || world.Party.Get(role) is not { } actor ||
            !actor.IsAlive() || !world.Party.IsBotDriven(actor)) return;
        if (entry.Table.Leader != actor) Taunt(boss, actor);
    }

    internal SimCharacter? Ranked(SimEnemy boss, int rank = 1)
    {
        if (!threat.TryGetValue(boss, out var entry)) return null;
        Refresh(boss, entry, "目标变更");
        return rank == 1 ? entry.Table.Leader : entry.Table.Rank(entry.CanTarget, entry.Table.Leader);
    }

    internal SimCharacter? SecondBuster(SimEnemy boss, SimCharacter? first)
    {
        // A missing second tank should not cancel the hit or count as a successful swap.
        var ranked = Ranked(boss, 2);
        var second = ranked ?? Ranked(boss);
        Note(boss, $"毁荡 · 首刀 {Seat(first)}，二刀 {Seat(second)}" +
            (first == ranked && ranked != null ? "" : " · 换仇未按预期完成，请核对挑衅、退避和存活情况"));
        return second;
    }

    private void UpdateThreat()
    {
        foreach (var (boss, entry) in threat)
        {
            if (!boss.IsAlive() || !boss.Targetable) continue;
            Refresh(boss, entry, "存活或分组变化");
            var leader = entry.Table.Leader;
            if (leader is ISimPartyMember seat && seat.Role.IsTank())
            {
                entry.UnsafeSince = null;
                Toggle(leader, true);
                if (Stage == 3) continue;
                var other = world.Party.Get(seat.Role == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank);
                if (other == null || !other.IsAlive() || !world.Party.IsBotDriven(other)) continue;
                var ratio = entry.Table.Read(other) / entry.Table.Read(leader);
                // The next burst can cross the entire margin in a single hit.
                // Behind a manual tank, stay out of stance until the scripted
                // swap or emergency takeover instead of racing their opener.
                if (!world.Party.IsBotDriven(leader) || ratio > 0.80m) Toggle(other, false);
                else if (ratio < 0.50m && Clock - phaseStart > 6 && Stance(leader)) Toggle(other, true);
                continue;
            }
            if (!entry.Engaged || Stage == 1 && PracticeSlice == 0 && Clock - phaseStart < 1f) continue;
            entry.UnsafeSince ??= Clock;
            if (Clock - entry.UnsafeSince < 1.5f) continue;
            var tank = world.Party.Get(entry.Planned);
            if (tank == null || !Eligible(boss, tank) || !world.Party.IsBotDriven(tank))
                tank = world.Party.Get(entry.Planned == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank);
            if (tank == null || !Eligible(boss, tank) || !world.Party.IsBotDriven(tank)) continue;
            Toggle(tank, true);
            Taunt(boss, tank);
        }
    }
}
