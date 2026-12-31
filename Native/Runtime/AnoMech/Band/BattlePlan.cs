using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Band;

internal record Cue(int Phase, float Time, int Seat, int Job, uint Skill, int Target = -1);
internal record Plan(string Name, Cue[] Cues, Anchor[] Anchors)
{
    internal static readonly string[] Seats = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];
    internal static readonly string[] Jobs = ["", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "",
        "Paladin", "Monk", "Warrior", "Dragoon", "Bard", "WhiteMage", "BlackMage", "Arcanist", "Summoner",
        "Scholar", "Rogue", "Ninja", "Machinist", "DarkKnight", "Astrologian", "Samurai", "RedMage", "BlueMage",
        "Gunbreaker", "Dancer", "Reaper", "Sage", "Viper", "Pictomancer"];
    internal static int Group(int job) => job switch { 19 or 21 or 32 or 37 => 0, 24 or 28 or 33 or 40 => 2, _ => 4 };
    internal static bool Fits(int seat, int job) => job is >= 19 and <= 42 and not (26 or 29 or 36)
        && seat is >= 0 and <= 7 && Group(job) == (seat < 2 ? 0 : seat < 4 ? 2 : 4);
    internal bool Valid => Name is { Length: > 0 and <= 64 } && !Name.Any(char.IsControl) &&
        Cues is { Length: > 0 and <= 1200 } && Cues.All(c => c != null && c.Phase is >= 1 and <= 5 &&
        c.Time is >= 0 and <= 450 && c.Target is >= -1 and <= 7 && Fits(c.Seat, c.Job) && Allowed(c.Job, c.Skill)) &&
        Cues.Distinct().Count() == Cues.Length && Cues.GroupBy(c => c.Seat).All(g => g.All(c => c.Job == g.First().Job)) &&
        Anchors is { Length: <= 200 } && Anchors.All(c => c != null && c.Phase is >= 1 and <= 5 &&
            c.Time is >= 0 and <= 450 && c.Skill is > 0 and <= 100000);
    // 1 = mitigation/barrier, 2 = recovery. A single hybrid cast generates one reminder.
    // CN action IDs. Only flag conservative, non-charge recasts as potential conflicts.
    private static readonly Dictionary<uint, (int Job, int Category, int Recast)> Rules = new()
    {
        [7535] = (-1, 1, 60),
        [7531] = (-1, 1, 90), [7549] = (-1, 1, 90), [7560] = (-1, 1, 90),
        [3542] = (19, 1, 0), [25746] = (19, 1, 0),
        [7382] = (19, 1, 10),
        [22] = (19, 1, 90), [3540] = (19, 1, 90),
        [17] = (19, 1, 120), [27] = (19, 1, 120), [7385] = (19, 1, 120), [36920] = (19, 1, 120),
        [30] = (19, 1, 420),
        [3541] = (19, 2, 0),
        [65] = (20, 2, 90),
        [3551] = (21, 1, 25), [16464] = (21, 1, 25), [25751] = (21, 1, 25),
        [40] = (21, 1, 90), [7388] = (21, 1, 90),
        [44] = (21, 1, 120), [36923] = (21, 1, 120),
        [3552] = (21, 2, 60),
        [7405] = (23, 1, 0),
        [7432] = (24, 1, 0), [37011] = (24, 1, 0),
        [25861] = (24, 1, 60),
        [16536] = (24, 1, 120),
        [120] = (24, 2, 0), [124] = (24, 2, 0), [131] = (24, 2, 0), [133] = (24, 2, 0), [135] = (24, 2, 0), [137] = (24, 2, 0), [3570] = (24, 2, 0), [16531] = (24, 2, 0), [16534] = (24, 2, 0), [37010] = (24, 2, 0),
        [3571] = (24, 2, 40),
        [7433] = (24, 2, 60),
        [3569] = (24, 2, 90),
        [140] = (24, 2, 180), [25862] = (24, 2, 180),
        [185] = (28, 1, 0), [186] = (28, 1, 0), [3585] = (28, 1, 0), [16546] = (28, 1, 0), [37013] = (28, 1, 0),
        [188] = (28, 1, 30),
        [16538] = (28, 1, 120), [25868] = (28, 1, 120),
        [189] = (28, 2, 0), [190] = (28, 2, 0), [7437] = (28, 2, 0), [16542] = (28, 2, 0),
        [3586] = (28, 2, 15),
        [3583] = (28, 2, 30),
        [7434] = (28, 2, 45),
        [16537] = (28, 2, 60), [16543] = (28, 2, 60), [25867] = (28, 2, 60),
        [16545] = (28, 2, 120),
        [3587] = (28, 2, 180), [37014] = (28, 2, 180),
        [16889] = (31, 1, 0),
        [25754] = (32, 1, 0),
        [7393] = (32, 1, 15),
        [3634] = (32, 1, 60),
        [16471] = (32, 1, 90),
        [3636] = (32, 1, 120), [36927] = (32, 1, 120),
        [3638] = (32, 1, 300),
        [16556] = (33, 1, 0), [37031] = (33, 1, 0),
        [3613] = (33, 1, 60), [25873] = (33, 1, 60),
        [16559] = (33, 1, 120),
        [3594] = (33, 2, 0), [3595] = (33, 2, 0), [3600] = (33, 2, 0), [3601] = (33, 2, 0), [3610] = (33, 2, 0), [3614] = (33, 2, 0), [16558] = (33, 2, 0), [25875] = (33, 2, 0), [37030] = (33, 2, 0),
        [7439] = (33, 2, 60), [16553] = (33, 2, 60), [16557] = (33, 2, 60),
        [3612] = (33, 2, 120),
        [25874] = (33, 2, 180),
        [25857] = (35, 1, 120),
        [16161] = (37, 1, 25), [25758] = (37, 1, 25),
        [16140] = (37, 1, 90), [16160] = (37, 1, 90),
        [16148] = (37, 1, 120), [36935] = (37, 1, 120),
        [16152] = (37, 1, 360),
        [16151] = (37, 2, 0),
        [16012] = (38, 1, 0),
        [24291] = (40, 1, 0), [24292] = (40, 1, 0), [37034] = (40, 1, 0),
        [24298] = (40, 1, 30),
        [24303] = (40, 1, 45),
        [24305] = (40, 1, 120), [24310] = (40, 1, 120), [24311] = (40, 1, 120),
        [24284] = (40, 2, 0), [24286] = (40, 2, 0), [24296] = (40, 2, 0), [24300] = (40, 2, 0),
        [24299] = (40, 2, 30), [24301] = (40, 2, 30),
        [24288] = (40, 2, 60), [24302] = (40, 2, 60), [24317] = (40, 2, 60),
        [24294] = (40, 2, 90),
        [37035] = (40, 2, 180),
        [34686] = (42, 1, 0),

    };
    internal static IEnumerable<uint> Skills(int job) => Rules.Keys.Where(id => Allowed(job, id));
    internal static bool Allowed(int job, uint skill) => skill switch
    {
        7531 or 7535 => Group(job) == 0,
        7549 => job is 20 or 22 or 30 or 34 or 39 or 41,
        7560 => job is 25 or 27 or 35 or 42,
        _ => Rules.TryGetValue(skill, out var rule) && job == rule.Job
    };
    internal static string DisplayJob(int job) => job switch
    {
        19 => "骑士", 21 => "战士", 32 => "暗黑骑士", 37 => "绝枪战士", 24 => "白魔法师",
        28 => "学者", 33 => "占星术士", 40 => "贤者", 20 => "武僧", 22 => "龙骑士",
        30 => "忍者", 34 => "武士", 39 => "钐镰客", 41 => "蝰蛇剑士", 23 => "吟游诗人",
        31 => "机工士", 38 => "舞者", 25 => "黑魔法师", 27 => "召唤师", 35 => "赤魔法师", 42 => "绘灵法师",
        _ => "待确认"
    };
    internal static string MatchSummary(Plan? plan, int stage, int seat, int job, bool mitigation,
        bool healing, bool hidden, bool voice, int seconds, float from, float until)
    {
        if (plan == null) return "未选战斗轴，请先导入、创建或接收方案。";
        if (stage is < 1 or > 5 || seat is < 0 or > 7 || job <= 0 || job >= Jobs.Length)
            return $"{plan.Name} · 等待选择练习起点和站位";
        var who = $"{Seats[seat]} {DisplayJob(job)} · P{stage}";
        var assigned = plan.Cues.Where(c => c.Seat == seat).ToArray();
        if (assigned.Length == 0) return $"{who} · 方案没有分配此站位";
        if (!assigned.Any(c => c.Job == job)) return $"{who} · 方案职业不符，请检查席位映射";
        var cues = assigned.Where(c => c.Job == job && c.Phase == stage && c.Time >= from && (until <= 0 || c.Time <= until)).ToArray();
        if (cues.Length == 0) return $"{who} · 本段无安排";
        var count = cues.Count(c => Category(c.Skill) == 1 ? mitigation : healing);
        if (count == 0) return $"{who} · 对应类型的提示已关闭";
        var output = hidden ? voice ? "仅语音" : "图文和语音均已关闭" : voice ? "图文和语音" : "仅图文";
        return $"{who} · {count} 条安排 · 提前 {seconds} 秒 · {output}";
    }
    internal static int Category(uint skill) => Rules.GetValueOrDefault(skill).Category;
    internal static IEnumerable<Cue> Conflicts(IEnumerable<Cue> entries)
    {
        foreach (var group in entries.GroupBy(c => (c.Phase, c.Seat, c.Skill)))
        {
            var cd = Rules.GetValueOrDefault(group.Key.Skill).Recast;
            if (cd == 0) continue;
            float prior = float.NegativeInfinity;
            foreach (var cue in group.OrderBy(c => c.Time))
            {
                if (cue.Time - prior < cd - 1) yield return cue;
                prior = cue.Time;
            }
        }
    }
}
internal record Anchor(int Phase, float Time, uint Skill);
internal record LogFight(int Id, string Name, long Start, long End, bool Kill, int[] Team);
internal record LogActor(int Id, string Name, int Job);
internal record LogReport(string Code, LogFight[] Fights, LogActor[] Actors);
internal record LogCast(long At, int Source, int Target, uint Skill, bool Begin);
internal sealed class Draft(LogFight fight, LogActor[] actors, List<LogCast> events)
{
    internal readonly LogActor[] Actors = actors.Where(a => fight.Team.Contains(a.Id)).ToArray();
    internal readonly int[] Roles = Enumerable.Repeat(-1, actors.Length).ToArray();
    internal readonly float[] Starts = AutoStarts(fight, events);
    internal void SuggestSeats()
    {
        for (int i = 0; i < Actors.Length; i++)
        {
            var group = Plan.Group(Actors[i].Job);
            if (Actors[i].Job is 28 or 40 && !Roles.Contains(3)) { Roles[i] = 3; continue; }
            for (int j = group; j < (group == 4 ? 8 : group + 2); j++)
                if (!Roles.Contains(j)) { Roles[i] = j; break; }
        }
    }
    private static float[] AutoStarts(LogFight fight, List<LogCast> events)
    {
        // Derive phase origins from windups, never from elapsed time of an unrelated pull.
        float[] start = [0, -1, -1, -1, -1];
        foreach (var e in events.Where(e => e.Begin && !fight.Team.Contains(e.Source)))
        {
            var marker = UmadLogMarkers.Origin(e.Skill);
            if (marker.Phase <= 1 || start[marker.Phase - 1] >= 0) continue;
            var time = (e.At - fight.Start) / 1000f - marker.Offset;
            if (time > 0) start[marker.Phase - 1] = time;
        }
        return start;
    }
    internal Plan Compile(string name)
    {
        if (!events.Any(e => !fight.Team.Contains(e.Source) &&
            (e.Skill == UmadConstants.ActionId.ViciousDestruction1 || UmadLogMarkers.Origin(e.Skill).Phase > 0)))
            throw new InvalidDataException("未发现绝妖星首领技能，请核对所选战斗。");
        var reached = events.Where(e => !fight.Team.Contains(e.Source)).Select(e => UmadLogMarkers.Origin(e.Skill).Phase).DefaultIfEmpty().Max();
        if (Starts.Take(Math.Max(reached, Array.FindLastIndex(Starts, s => s >= 0) + 1)).Any(s => s < 0))
            throw new InvalidDataException("转场信息不完整，请补齐已进入阶段的起点。");
        var byId = new Dictionary<int, (int Seat, int Job)>();
        for (int i = 0; i < Actors.Length; i++)
        {
            if (Roles[i] == -1) continue;
            if (!Plan.Fits(Roles[i], Actors[i].Job) || byId.Values.Any(v => v.Seat == Roles[i]))
                throw new InvalidDataException("请确认职业和席位，不能重复选座。");
            byId.Add(Actors[i].Id, (Roles[i], Actors[i].Job));
        }
        var duration = (fight.End - fight.Start) / 1000f;
        float previous = -1;
        foreach (var s in Starts)
        {
            if (s == -1) continue;
            if (!float.IsFinite(s) || s <= previous || s >= duration) throw new InvalidDataException("请按顺序确认各阶段开始秒数。");
            previous = s;
        }
        var cues = new List<Cue>();
        var anchors = new List<Anchor>();
        foreach (var e in events.OrderBy(e => e.At))
        {
            var time = (e.At - fight.Start) / 1000f;
            if (time < 0 || time > duration) continue;
            int index = Array.FindLastIndex(Starts, s => s >= 0 && time >= s);
            if (index < 0) continue;
            var at = time - Starts[index];
            if (at > 450) throw new InvalidDataException("阶段过长，请核对缺失的转场秒数。");
            if (e.Begin && !fight.Team.Contains(e.Source) && e.Skill is > 0 and <= 100000 && anchors.Count < 200)
                anchors.Add(new(index + 1, at, e.Skill));
            if (!e.Begin && byId.TryGetValue(e.Source, out var user) && Plan.Allowed(user.Job, e.Skill))
                cues.Add(new(index + 1, at, user.Seat, user.Job, e.Skill, byId.TryGetValue(e.Target, out var dst) ? dst.Seat : -1));
        }
        var plan = new Plan(name.Trim(), cues.Distinct().ToArray(), anchors.ToArray());
        if (!plan.Valid) throw new InvalidDataException("没有可用的治疗或减伤技能，请检查记录、名称与席位。");
        return plan;
    }
}

internal sealed class Timeline
{
    private Cue[] cues = [];
    private Anchor[] anchors = [];
    internal readonly Dictionary<Cue, float> Actual = new();
    private readonly HashSet<Cue> announced = [];
    private float adjustment;
    private float lastAnchor;
    internal float Now { get; private set; }
    internal int Phase { get; private set; }
    internal IReadOnlyList<Cue> Selected => cues;
    internal void Begin(Plan? plan, int phase, int seat, int job, float offset)
    {
        Phase = phase;
        adjustment = 0;
        Now = offset;
        lastAnchor = -1;
        Actual.Clear();
        announced.Clear();
        cues = plan?.Cues.Where(c => c.Seat == seat && c.Phase == phase && c.Job == job && c.Time >= offset)
            .OrderBy(c => c.Time).ToArray() ?? [];
        anchors = plan?.Anchors.Where(a => a.Phase == phase && a.Time >= offset).ToArray() ?? [];
    }
    internal void Tick(float reference) => Now = reference + adjustment;
    internal void Align(uint skill)
    {
        var matches = anchors.Where(a => a.Skill == skill && a.Time > lastAnchor && Math.Abs(a.Time - Now) <= 4).Take(2).ToArray();
        if (matches.Length != 1) return;
        lastAnchor = matches[0].Time;
        adjustment += lastAnchor - Now;
        Now = lastAnchor;
    }
    internal Cue? Resolve(uint skill, int target)
    {
        var match = cues.Where(c => c.Skill == skill && (c.Target < 0 || c.Target == c.Seat || c.Target == target)
            && !Actual.ContainsKey(c) && Math.Abs(c.Time - Now) <= 6).MinBy(c => Math.Abs(c.Time - Now));
        if (match != null) Actual[match] = Now;
        return match;
    }
    internal IEnumerable<Cue> Next(Configuration cfg) => cues.Where(c => !Actual.ContainsKey(c) &&
        (Plan.Category(c.Skill) == 1 ? cfg.MitigationHints : cfg.HealingHints) &&
        c.Time >= Now - .75f && c.Time <= Now + Math.Clamp(cfg.HintSeconds, 1, 10));
    internal bool First(Cue cue) => announced.Add(cue);
}
