using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P4Full;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P5Full;
using AnoMech.Scenarios.Umad.P5Celestriad;
using static AnoMech.Scenarios.Umad.UmadPick;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad;

// Wire order for version 1. A global choice uses only column zero.
internal enum UmadPick
{
    Tether, Fire, Laser, Poison, Gravity, Arrows, Will, Gaze,
    Towers, End, Wing,
    Element, Wind, Number, Line, Slap, Stomp,
    FloodDebuff, FloodTruth, Eye, EyeTruth, Bomb,
    Rotation, Holy, Debuff, Catastrophe, IceSafe
}

internal sealed class UmadAssignments
{
    internal sealed record Field(UmadPick Key, int Stage, bool Global, string Label, params string[] Choices);
    internal static readonly Field[] Fields =
    [
        new(Tether, 1, false, "一神像 · 连线", "被连线", "无连线"),
        new(Fire, 1, true, "一神像 · 火球", "分摊", "分散"),
        new(Laser, 1, false, "一神像 · 激光", "吃激光", "补塔"),
        new(Poison, 1, false, "一神像 · 一毒", "带毒", "无毒"),
        new(Gravity, 1, false, "二神像 · 连线", "先重力", "先岩石"),
        new(Arrows, 1, false, "三神像 · 箭头", "同向", "异向"),
        new(Will, 1, false, "三神像 · 心智", "混乱", "睡眠"),
        new(Gaze, 1, true, "三神像 · 眼睛", "紫眼", "黄问号眼"),
        new(Towers, 2, false, "八塔分组", "A 组", "B 组"),
        new(End, 2, true, "八塔后终结", "过去", "未来"),
        new(Wing, 2, true, "破坏之翼", "东亮躲西", "西亮躲东"),
        new(Element, 3, false, "一运 · 夜音", "火", "水", "无水火"),
        new(Wind, 3, false, "真空波", "混沌之风", "混沌之逆风"),
        new(Number, 3, false, "麻将号", "1", "2", "3", "4", "5", "6", "7", "8"),
        new(Line, 3, false, "黑洞 · 土号", "1 号土", "2 号土", "3 号土"),
        new(Slap, 3, true, "第一轮耳光", "八人分摊", "三向分散"),
        new(Stomp, 3, false, "踩塔顺序", "先分摊", "先踩塔"),
        new(FloodDebuff, 4, false, "鸳鸯锅", "超越死亡", "亚拉戈领域"),
        new(FloodTruth, 4, true, "无之泛滥", "真", "假"),
        new(Eye, 4, false, "第一轮石化眼", "石化眼", "人群"),
        new(EyeTruth, 4, true, "第一轮真假", "真", "假"),
        new(Bomb, 4, false, "加速度炸弹", "真炸弹", "假炸弹"),
        new(Rotation, 5, true, "洪水旋转", "顺时针", "逆时针"),
        new(Holy, 5, false, "交响曲一 · 首轮", "吃神圣", "不吃神圣"),
        new(Debuff, 5, false, "三星 · 易伤", "火", "冰", "雷", "闲人"),
        new(Catastrophe, 5, true, "三星 · 第一轮", "龙卷", "地震"),
        new(IceSafe, 1, true, "一神像 · 冰安全区", "TN 左上 / DPS 右下", "TN 左下 / DPS 右上")
    ];

    private static readonly PartyRole[] Roles = Enum.GetValues<PartyRole>();
    private static readonly PartyRole[] Support = Roles[..4], Damage = Roles[4..];
    private readonly byte[] values = new byte[Fields.Length * 8];
    internal UmadPracticeSelectionMode Mode { get; set; } = UmadPracticeSelectionMode.SmartRotation;
    internal int Get(UmadPick key, PartyRole role = 0) => values[8 * (int)key + (Fields[(int)key].Global ? 0 : (int)role)];
    internal void Set(UmadPick key, PartyRole role, int value)
    {
        var field = Fields[(int)key];
        if ((uint)value > field.Choices.Length || (uint)role >= 8) throw new ArgumentOutOfRangeException();
        values[8 * (int)key + (field.Global ? 0 : (int)role)] = (byte)value;
    }
    internal bool Any(UmadPick key) => Roles.Any(r => Get(key, r) != 0);
    internal void Reset(int stage)
    {
        foreach (var f in Fields.Where(f => f.Stage == stage)) Array.Clear(values, (int)f.Key * 8, 8);
    }
    internal string Encode() => "1" + (int)Mode + string.Concat(values.Select(x => (char)('0' + x)));
    internal static UmadAssignments Read(string? data)
    {
        var plan = new UmadAssignments();
        if (data?.Length == 2 + 8 * (int)IceSafe) data += "00000000";
        if (data == null || data.Length != 2 + plan.values.Length || data[0] != '1' || data[1] is < '0' or > '2') return plan;
        plan.Mode = (UmadPracticeSelectionMode)(data[1] - '0');
        for (int i = 0; i < plan.values.Length; ++i)
        {
            var field = Fields[i / 8];
            var value = data[i + 2] - '0';
            if ((uint)value > field.Choices.Length || field.Global && i % 8 != 0 && value != 0) return new();
            plan.values[i] = (byte)value;
        }
        return plan.Conflict() == null ? plan : new();
    }

    // Solo preferences follow the player even after a job change. Room preferences follow seats.
    internal UmadAssignments ForPlayer(PartyRole role)
    {
        var result = new UmadAssignments { Mode = Mode };
        foreach (var f in Fields)
            if (f.Key != Holy || !role.IsTank()) result.Set(f.Key, role, Get(f.Key, PartyRole.ShieldHealer));
        return result;
    }

    private bool? Yes(UmadPick key) => Get(key) switch { 1 => true, 2 => false, _ => null };
    private bool? DpsFirst(UmadPick key)
    {
        foreach (var r in Roles)
            if (Get(key, r) != 0) return r.IsDps() == (Get(key, r) == 1);
        return null;
    }
    private bool Fits(UmadPick key, PartyRole role, int slot) => Get(key, role) == 0 || Get(key, role) == slot;
    private static PartyRole[]? Arrange(PartyRole[] pool, Func<PartyRole, int, bool> fits, Rng? rng)
    {
        var order = rng == null ? pool : rng.Shuffle(pool).ToArray();
        var result = new PartyRole[pool.Length];
        bool Place(int pos, int taken)
        {
            if (pos == pool.Length) return true;
            foreach (var r in order)
            {
                var bit = 1 << (int)r;
                if ((taken & bit) != 0 || !fits(r, pos)) continue;
                result[pos] = r;
                if (Place(pos + 1, taken | bit)) return true;
            }
            return false;
        }
        return Place(0, 0) ? result : null;
    }
    private PartyRole[]? Group(UmadPick key, PartyRole[] group, Rng? rng) =>
        Arrange(group, (r, i) => Fits(key, r, key switch
        {
            Laser => i < 2 ? 1 : 2,
            Poison => i == 0 ? 1 : 2,
            Element => Math.Min(i + 1, 3),
            FloodDebuff => i % 2 + 1,
            Holy => i < 3 ? 1 : 2,
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        }), rng);

    private PartyRole[] Pairs(PartyRole[] group) => group.Where(anchor => group.All(r =>
        Fits(Towers, r, ((int)anchor ^ (int)r) % 2 + 1))).ToArray();

    private (PartyRole[] Roles, bool First, bool Second)? Eyes(Rng? rng)
    {
        int[] order = [0, 1, 2, 3];
        foreach (var code in rng == null ? order : rng.Shuffle(order).ToArray())
        {
            var first = (code & 1) != 0;
            var second = (code & 2) != 0;
            if (Yes(EyeTruth) is { } want && first != want) continue;
            bool Valid(PartyRole r, int i) => Fits(Eye, r, i == 0 ? 1 : 2) && Fits(Bomb, r, (i < 2 ? first : second) ? 1 : 2);
            if (Arrange(Support, Valid, rng) is { } s && Arrange(Damage, Valid, rng) is { } d)
                return ([.. s, .. d], first, second);
        }
        return null;
    }

    internal string? Conflict()
    {
        foreach (var key in new[] { Tether, Gravity, Arrows, Will, Stomp })
            if (DpsFirst(key) is { } d && Roles.Any(r => !Fits(key, r, r.IsDps() == d ? 1 : 2)))
                return Fields[(int)key].Label + "按 TN 和 DPS 分组，同组必须相同，两组必须相反。";
        foreach (var group in new[] { Support, Damage })
        {
            foreach (var key in new[] { Laser, Poison, Element, FloodDebuff })
                if (Group(key, group, null) == null)
                    return (group == Support ? "TN 组" : "DPS 组") + (key switch
                    {
                        Laser => "须有两人吃激光、两人补塔。",
                        Poison => "须有一人带一毒。",
                        Element => "须有一火、一水、两人无水火。",
                        _ => "两种鸳鸯锅状态各需两人。"
                    });
            if (Pairs(group).Length == 0) return "八塔搭档必须同组，另一对必须异组。";
        }
        if (Roles.Count(r => Get(Wind, r) == 1) > 5 || Roles.Count(r => Get(Wind, r) == 2) > 6) return "混沌之风需 2～5 人。";
        if (Roles.Select(r => Get(Number, r)).Where(x => x > 0).GroupBy(x => x).Any(g => g.Count() > 1)) return "同一麻将号只能指定给一个人。";
        if (Any(Line) && !UmadP3BlackHoleState.CanSeat(Roles.Where(r => Get(Line, r) != 0)
            .ToDictionary(r => r, r => ((int?)Get(Line, r), (bool?)null)))) return "黑洞土号无法按 3、3、2 和职业限制分配。";
        if (Eyes(null) == null) return "石化眼与炸弹的真假或人数冲突。";
        if (Roles.Any(r => r.IsTank() && Get(Holy, r) != 0) || Group(Holy, Roles[2..], null) == null) return "首轮神圣只点三名非坦克。";
        if (Roles.Select(r => Get(Debuff, r)).Where(x => x > 0).GroupBy(x => x).Any(g => g.Count() > 2)) return "三星同种易伤最多两人。";
        return null;
    }

    internal void Apply(UmadP1FullStateOverrides options, Rng rng)
    {
        options.Gi1.DpsGetsTether = DpsFirst(Tether);
        options.Gi1.Fire1IsStack = Yes(Fire);
        options.Gi1.Ice1DiagonalB = !Yes(IceSafe);
        if (Any(Laser))
            options.Gi1.LaserTargets = [.. Group(Laser, Support, rng)!.Take(2), .. Group(Laser, Damage, rng)!.Take(2)];
        if (Any(Poison))
        {
            options.Gi1.Trap1Support = Group(Poison, Support, rng)![0];
            options.Gi1.Trap1Dps = Group(Poison, Damage, rng)![0];
        }
        options.Gi2.R1DpsGetsGravity = DpsFirst(Gravity);
        options.Gi2.R2DpsGetsGravity = !DpsFirst(Gravity);
        options.Gi3.DpsGetsDifferent = !DpsFirst(Arrows);
        options.Gi3.DpsGetsConfused = DpsFirst(Will);
        options.Gi3.GazeInverted = !Yes(Gaze);
    }

    internal void Apply(UmadP2FullStateOverrides options, Rng rng)
    {
        if (Any(Towers))
        {
            options.Forsaken.SupportStackRole = rng.NextObj(Pairs(Support));
            options.Forsaken.DpsStackRole = rng.NextObj(Pairs(Damage));
        }
        if (Yes(End) is { } past) options.Forsaken.EndAttacks[3] = past ? EndAttack.PastsEnd : EndAttack.FuturesEnd;
        options.FirstWingsEastUnsafe = Yes(Wing);
    }

    internal void Apply(UmadP3FullStateOverrides options, Rng rng)
    {
        if (Yes(Slap) is { } stack) options.FirstSlap = stack ? ActionId.SlapHappy_Left : ActionId.SlapHappy_Right;
        options.SupportsStackFirst = !DpsFirst(Stomp);
        options.Assignments = this;
    }

    internal void AssignElements(PartyRole[] supports, PartyRole[] dps, Rng rng)
    {
        if (!Any(Element)) return;
        Group(Element, Support, rng)!.CopyTo(supports, 0);
        Group(Element, Damage, rng)!.CopyTo(dps, 0);
    }

    internal void AssignWind(PartyRole[] shuffled, ref int count, Rng rng)
    {
        if (!Any(Wind)) return;
        count = Math.Clamp(count, Roles.Count(r => Get(Wind, r) == 1), 8 - Roles.Count(r => Get(Wind, r) == 2));
        var split = count;
        Arrange(Roles, (r, i) => Fits(Wind, r, i < split ? 1 : 2), rng)!.CopyTo(shuffled, 0);
    }

    internal void AssignNumbers(List<PartyRole> numbers)
    {
        foreach (var r in Roles)
        {
            int dest = Get(Number, r) - 1;
            if (dest < 0) continue;
            var source = numbers.IndexOf(r);
            (numbers[source], numbers[dest]) = (numbers[dest], numbers[source]);
        }
    }

    internal void AssignLines(UmadP3BlackHoleStateOverrides lines, PartyRole local)
    {
        foreach (var r in Roles)
            if (Get(Line, r) is > 0 and var line)
            {
                lines.LineNumber[r] = line;
                if (r == local) lines.LineNumber.Mine = line;
            }
    }

    internal void Apply(UmadP4FullStateOverrides options, Rng rng)
    {
        var ks = options.KefkaSays;
        if (Any(FloodDebuff)) ks.Wave3 = [.. Group(FloodDebuff, Support, rng)!, .. Group(FloodDebuff, Damage, rng)!];
        ks.ExdeathCast4Real = Yes(FloodTruth);
        ks.ExdeathCast1Real = Yes(EyeTruth);
        if (Any(Eye) || Any(Bomb))
        {
            var wave = Eyes(rng)!.Value;
            ks.Wave1 = wave.Roles;
            ks.ExdeathCast1Real = wave.First;
            ks.ExdeathCast2 = wave.Second ? ExdeathCast2Mode.Real : ExdeathCast2Mode.Fake;
        }
    }

    internal void Apply(UmadP5FullStateOverrides options, Rng rng)
    {
        options.Flood.RotationClockwise = Yes(Rotation);
        if (Any(Holy)) options.HolySeats = Group(Holy, Roles[2..], rng)![..3];
        foreach (var r in Roles)
            if (Get(Debuff, r) is > 0 and var element)
                options.Celestriad.Debuff[r] = (CelestriadDebuff)(element - 1);
        if (Yes(Catastrophe) is { } aero)
            options.Celestriad.Set1 = aero ? CatastrophicVariantOverride.Aero : CatastrophicVariantOverride.Earth;
    }
}
