using System;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1Full;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad;

internal sealed partial class UmadRun
{
    internal event Action<PartyRole, Vector3, string, Vector2?>? Penalty;

    private void ReviewAttendance(ActionResolved action)
    {
        if (Penalty == null) return;
        var count = action.Hits.Count;
        var origin = action.Origin.Position;
        var center = new Vector2(origin.X, origin.Z);
        if (action.Action.ActionId == ActionId.FlagrantFireStack && count < 4 &&
            phase is UmadP1FullScenario { FireHolders: { } holders })
        {
            // A merged pair of markers cannot reliably identify a missing group.
            var support = action.Hits.Contains(world.Party.Get(holders.Support));
            var dps = action.Hits.Contains(world.Party.Get(holders.Dps));
            if (support == dps) return;
            var group = support ? "TN" : "DPS";
            var holder = support ? holders.Support : holders.Dps;
            if (count == 1)
            {
                Penalty.Invoke(holder, origin, $"{group} 火分摊 1/4 · {Seat(action.Hits[0])} 携带分摊，判定范围内没有队友", null);
                return;
            }
            if (count == 2)
            {
                Penalty.Invoke((PartyRole)(-1), default, $"{group} 火分摊 2/4 · 小组未集合", null);
                return;
            }
            var start = support ? 0 : 4;
            for (var i = start; i < start + 4; i++)
                Missing(i, center, $"{group} 火分摊 {count}/4");
        }
        else if (action.Action.ActionId == ActionId.ThePathOfLight && count < 2 &&
                 phase is UmadP2FullScenario { CurrentTowerPlan: { } plan })
        {
            for (var i = 0; i < 8; i++)
                if (plan[i] is { } spot && Vector2.DistanceSquared(spot, center) <= 4f * 4f)
                    Missing(i, spot, $"光之波动 · 双人塔 {count}/2");
        }

        void Missing(int slot, Vector2 reference, string mechanic)
        {
            if (world.Party.Get(slot) is not { } actor || !actor.IsAlive() || action.Hits.Contains(actor)) return;
            Penalty?.Invoke((PartyRole)slot, actor.Position, $"{mechanic} · {Seat(actor)} 未进入判定范围", reference);
        }
    }

    public void OnStatusAdded(StatusAdded added)
    {
        if (added.Holder is not ISimPartyMember member ||
            added.StatusId is not (StatusId.DamageDown or StatusId.Petrification or StatusId.DeepFreeze)) return;
        // The P3 movement check applies both effects for the same mistake.
        if (added.StatusId == StatusId.DamageDown && added.Action == null &&
            Stage == 3 && added.Holder.HasStatus(StatusId.DeepFreeze)) return;
        var id = added.Action?.ActionId ?? 0;
        var role = member.Role;
        var (mechanic, reference) = phase is UmadP1FullScenario first && IsElement(id)
            ? first.IceReview(role) : ("", (Vector2?)null);
        var reason = ExplainPenalty(added.StatusId, id);
        if (mechanic.Length != 0) reason = mechanic + " · " + reason;
        if (id == ActionId.TowerBigBang)
        {
            // An empty tower hits everyone. Do not assign the miss to each victim.
            if (role != world.Party.PlayerRole) return;
            world.Teaching.RecordMistake(role, reason);
            Penalty?.Invoke((PartyRole)(-1), default, reason, null);
            return;
        }
        world.Teaching.RecordMistake(role, reason);
        Penalty?.Invoke(role, added.PositionAtGain, reason, reference);
    }

    private static bool IsElement(uint id) => id is ActionId.BlizzardIIIBlowout_Real or
        ActionId.BlizzardIIIBlowout_FakeAnim or ActionId.ThrummingThunderIII_Real or ActionId.ThrummingThunderIII_FakeAnim;

    internal static string ExplainPenalty(ushort status, uint id)
    {
        if (status == StatusId.DeepFreeze) return "冰封检测期间位移不足，遭到冻结并获得伤害降低。判定时保持移动。";
        if (status == StatusId.Petrification) return id == ActionId.WhiteHole
            ? "白洞结算时体力未满，遭到石化。结算前需回满体力。" : "遭到石化";
        var cause = id switch
        {
            ActionId.BlizzardIIIBlowout_FakeAnim => "扩大大冰封（假冰）命中。留在了提示外，应站进假扇形",
            ActionId.BlizzardIIIBlowout_Real => "扩大大冰封（真冰）命中。应离开扇形范围",
            ActionId.ThrummingThunderIII_FakeAnim => "假雷命中。应进入假雷提示范围，同时避开真实伤害区",
            ActionId.ThrummingThunderIII_Real => "真雷命中。应离开雷电直线范围",
            ActionId.IndolentWill => "视线判定时面向神像，应背对",
            ActionId.AveMaria => "反向视线判定时未面向神像，应面向神像",
            ActionId.BlackSpark => "碰到黑洞，需避开其移动路径",
            ActionId.Shockwave => "被冲击波命中，检查本次旋转后的安全区",
            ActionId.TowerBigBang => "爆炸塔无人踩，导致全队受罚",
            _ => id == 0 ? "未记录到来源" : "被「" + ActionLabel(id) + "」命中"
        };
        return cause + " · 伤害降低";
    }

    private static string ActionLabel(uint id)
    {
        try { return Natives.Data.ActionName(id); }
        catch { return $"技能 {id:X}"; }
    }
}
