using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P1GravenImage1;
using AnoMech.Scenarios.Umad.P1GravenImage2;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P3LimitCut;
using AnoMech.Scenarios.Umad.P4Full;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Full;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad;

internal enum UmadPracticeSelectionMode
{
    Random = 0,
    SmartRotation = 1,
    Manual = 2,
}

internal enum UmadP1DrillSlice
{
    FullP1 = 0,
    Gi1Wave1 = 1,
    Gi1Wave2 = 2,
    Gi2All = 3,
    Gi3All = 4,
}

internal readonly record struct UmadDrillSliceSpec(
    int Stage,
    int SliceIndex,
    string ShortLabel,
    string FullTitle,
    float ShiftSeconds,
    float EndFightTime,
    string Hint)
{
    internal bool IsFull => SliceIndex == 0;
}

internal readonly record struct UmadP1SliceSpec(
    UmadP1DrillSlice Slice,
    string ShortLabel,
    string FullTitle,
    float ShiftSeconds,
    float EndFightTime,
    string Hint);

internal enum TriChoice
{
    Auto = 0,
    A = 1,
    B = 2,
}

internal enum P3LineChoice
{
    Auto = 0,
    Line1 = 1,
    Line2 = 2,
    Line3 = 3,
}

internal enum P5CelestriadChoice
{
    Auto = 0,
    Fire = 1,
    Ice = 2,
    Lightning = 3,
    Free = 4,
}

internal sealed record UmadCoverageItem(string Key, string Label, int Count);

internal sealed record UmadStageCoverage(
    int Stage,
    int SeenCount,
    int TotalCount,
    IReadOnlyList<UmadCoverageItem> Items);

internal sealed class UmadManualOverrides
{
    // P1
    public TriChoice P1Gi1Tether { get; set; }      // A=我被连线, B=我无连线
    public TriChoice P1Gi1Fire { get; set; }        // A=4人分摊, B=8人分散
    public TriChoice P1Gi1Laser { get; set; }       // A=我吃激光, B=我补踩塔
    public TriChoice P1Gi1Trap1 { get; set; }       // A=我是1毒, B=我无毒
    public TriChoice P1Gi2Role { get; set; }        // A=1轮重力→2轮岩石, B=1轮岩石→2轮重力
    public TriChoice P1Gi3Arrows { get; set; }      // A=同向箭头, B=异向箭头
    public TriChoice P1Gi3Will { get; set; }        // A=混乱踩箭头, B=睡眠站定
    public TriChoice P1Gi3Gaze { get; set; }        // A=紫眼(背对), B=黄问号眼(面对)

    // P2
    public TriChoice P2Group { get; set; }          // A=A组(踩1238), B=B组(踩4567)
    public TriChoice P2LastEnd { get; set; }        // A=过去终结(8塔留A), B=未来终结(8塔穿C)
    public TriChoice P2FirstWing { get; set; }      // A=东翼打东(去西), B=西翼打西(去东)

    // P3
    public P3PlayerElementOverride P3Element { get; set; } = P3PlayerElementOverride.Auto;
    public P3PlayerWindOverride P3Wind { get; set; } = P3PlayerWindOverride.Auto;
    public int P3PlayerNumber { get; set; }         // 0=随机, 1..8
    public P3LineChoice P3BlackHoleLine { get; set; } = P3LineChoice.Auto;
    public TriChoice P3FirstSlap { get; set; }      // A=8人抱团分摊, B=三向分散
    public TriChoice P3StompOrder { get; set; }     // A=我先分摊→换踩塔, B=我先踩塔→换分摊

    // P4
    public TriChoice P4FloodDebuff { get; set; }    // A=超越死亡, B=亚拉戈领域
    public TriChoice P4FloodTruth { get; set; }     // A=无问号(真), B=有问号(假)
    public TriChoice P4Gaze1Role { get; set; }      // A=我是石化眼, B=我是人群
    public TriChoice P4Gaze1Truth { get; set; }     // A=真眼(背对), B=假眼(互看)
    public TriChoice P4AccelBomb { get; set; }      // A=真炸弹(停手), B=假炸弹(移动)

    // P5
    public TriChoice P5FloodRotation { get; set; }  // A=顺时针, B=逆时针
    public TriChoice P5Orch1Holy { get; set; }      // A=1波吃神圣(2波退外), B=1波不吃(2波进内)
    public P5CelestriadChoice P5CelestriadDebuff { get; set; } = P5CelestriadChoice.Auto;
    public TriChoice P5CelestriadSet1 { get; set; } // A=龙卷(站内), B=地震(站外)

    public void ResetStage(int stage)
    {
        switch (stage)
        {
            case 1:
                P1Gi1Tether = P1Gi1Fire = P1Gi1Laser = P1Gi1Trap1 = P1Gi2Role = P1Gi3Arrows = P1Gi3Will = P1Gi3Gaze = TriChoice.Auto;
                break;
            case 2:
                P2Group = P2LastEnd = P2FirstWing = TriChoice.Auto;
                break;
            case 3:
                P3Element = P3PlayerElementOverride.Auto;
                P3Wind = P3PlayerWindOverride.Auto;
                P3PlayerNumber = 0;
                P3BlackHoleLine = P3LineChoice.Auto;
                P3FirstSlap = P3StompOrder = TriChoice.Auto;
                break;
            case 4:
                P4FloodDebuff = P4FloodTruth = P4Gaze1Role = P4Gaze1Truth = P4AccelBomb = TriChoice.Auto;
                break;
            case 5:
                P5FloodRotation = P5Orch1Holy = P5CelestriadSet1 = TriChoice.Auto;
                P5CelestriadDebuff = P5CelestriadChoice.Auto;
                break;
        }
    }
}

// Drives per-pull branch coverage tracking, Smart Full-Coverage Rotation, and Manual overrides
// across Dancing Mad P1-P5 so players can experience every role-facing mechanic variation.
internal sealed class UmadPracticeDirector
{
    internal static UmadPracticeDirector Active { get; } = new();

    private static readonly PartyRole[] Supports =
        [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static readonly (string Key, string Label)[][] StageBranches =
    [
        [
            ("p1.tether.yes", "1像连线"), ("p1.tether.no", "1像无连线"),
            ("p1.fire.stack", "1像分摊"), ("p1.fire.spread", "1像分散"),
            ("p1.laser.yes", "吃激光"), ("p1.laser.no", "补踩塔"),
            ("p1.trap1.yes", "1毒持有"), ("p1.trap1.no", "1毒吃击退"),
            ("p1.gi2.grav", "2像先重力"), ("p1.gi2.rock", "2像先岩石"),
            ("p1.arrow.same", "同向箭头"), ("p1.arrow.diff", "异向箭头"),
            ("p1.will.conf", "混乱踩箭"), ("p1.will.sleep", "睡眠站定"),
            ("p1.gaze.normal", "紫眼背对"), ("p1.gaze.invert", "黄眼面对"),
        ],
        [
            ("p2.group.a", "A组(1238)"), ("p2.group.b", "B组(4567)"),
            ("p2.end.past", "8塔过去留A"), ("p2.end.future", "8塔未来穿C"),
            ("p2.wing.west", "单翼躲西"), ("p2.wing.east", "单翼躲东"),
        ],
        [
            ("p3.elem.fire", "夜音火点名"), ("p3.elem.stack", "夜音人群"),
            ("p3.wind.head", "混沌之风背对"), ("p3.wind.tail", "混沌之逆风面对"),
            ("p3.bh.line1", "黑洞1号(攻)"), ("p3.bh.line2", "黑洞2号(锁)"), ("p3.bh.line3", "黑洞3号(禁)"),
            ("p3.stomp.stack", "先分摊后塔"), ("p3.stomp.tower", "先塔后分摊"),
        ],
        [
            ("p4.flood.bd", "超越死亡"), ("p4.flood.af", "亚拉戈"),
            ("p4.flood.true", "鸳鸯锅真"), ("p4.flood.fake", "鸳鸯锅假"),
            ("p4.gaze.eye", "当石化眼"), ("p4.gaze.crowd", "当人群"),
            ("p4.gaze.true", "真眼背对"), ("p4.gaze.fake", "假眼互看"),
            ("p4.bomb.true", "真炸弹停手"), ("p4.bomb.fake", "假炸弹移动"),
        ],
        [
            ("p5.flood.cw", "洪水顺时针"), ("p5.flood.ccw", "洪水逆时针"),
            ("p5.orch.holy", "交响1波神圣"), ("p5.orch.in", "交响2波进内"),
            ("p5.cel.fire", "三星火易伤"), ("p5.cel.ice", "三星冰易伤"),
            ("p5.cel.light", "三星雷易伤"), ("p5.cel.free", "三星闲人"),
            ("p5.cel.aero", "龙卷(站内)"), ("p5.cel.earth", "地震(站外)"),
        ],
    ];

    private readonly Dictionary<string, int> counts = new();
    private readonly Dictionary<(int Stage, int Seed, string Key), int> lockedChoices = new();
    private int currentStageContext;
    private int currentSeedContext;

    internal UmadPracticeSelectionMode Mode { get; set; } = UmadPracticeSelectionMode.Random;
    internal UmadManualOverrides Manual { get; } = new();
    internal int? LockedSeed { get; set; }
    internal string LastPullSummary { get; private set; } = "";

    internal bool OnlyStage { get; set; }
    private readonly int[] selectedSlices = new int[5];

    internal UmadP1DrillSlice P1DrillSlice
    {
        get => (UmadP1DrillSlice)selectedSlices[0];
        set => SetSelectedSlice(1, (int)value);
    }
    internal bool AutoLoopDrill { get; set; } = true;
    internal bool AutoLoopP1Drill
    {
        get => AutoLoopDrill;
        set => AutoLoopDrill = value;
    }
    internal bool SkipCountdownOnce { get; set; }
    internal string LastDrillBanner { get; private set; } = "";
    internal int DrillCleanStreak { get; private set; }

    internal static readonly UmadDrillSliceSpec[][] AllStageSlices =
    [
        // P1
        [
            new(1, 0, "完整P1", "P1 全流程（开场→15%转P2）", 0f, float.MaxValue,
                "完整打通 P1 全部三轮神像与 DPS 转场检测。"),
            new(1, 1, "①连线冰火", "P1 1神像① · 连线击退 + 上火下冰", 24.0f, 40.8f,
                "跳过开场死刑，3秒直入 1神像连线击退与真假上火下冰（约 17 秒/轮）。"),
            new(1, 2, "②激光1毒", "P1 1神像② · 激光补塔 + 1传毒 + 上雷下冰", 36.0f, 56.5f,
                "3秒直入横向激光排队、补踩爆炸塔、1传毒击退与上雷下冰（约 20 秒/轮）。"),
            new(1, 3, "③2像黑泥", "P1 2神像 · 重力黑泥 + 岩石 + 半场刀 + 2传毒踩泥", 75.5f, 128.8f,
                "自动挂好 2毒，3秒直入 2神像 1外2内放泥、6m岩石、半场刀与4人踩泥（约 53 秒/轮）。"),
            new(1, 4, "④3像16箭", "P1 3神像 · 方逆16箭头 + 3传毒 + 混乱 + 神像眼", 144.0f, 191.0f,
                "自动挂好 3毒，3秒直入方逆放16箭头、全固定混乱踩箭与紫/黄神像眼（约 47 秒/轮）。"),
        ],
        // P2
        [
            new(2, 0, "完整P2", "P2 全流程（终末双腕→8塔→异三角）", 0f, float.MaxValue,
                "完整打通 P2 神凯夫卡遗弃末世 8 塔与异三角压血转场。"),
            new(2, 1, "①遗弃末世8塔", "P2 · 遗弃末世 8 轮双人塔 + 过去/未来终结", 16.5f, 135.5f,
                "跳过开场双腕，3秒直入 2222 混优闲固 8 轮双人塔与 4 次半场终结。"),
            new(2, 2, "②单翼异三角双翼", "P2 · 破坏之翼单翼 + 3-1-3 异三角 + 双翼死刑", 138.0f, 171.5f,
                "跳过 2 分钟 8 塔，3秒直入单翼、第1轮三角穿炸与双翼远近死刑（约 34 秒/轮）。"),
        ],
        // P3
        [
            new(3, 0, "完整P3", "P3 全流程（一运夜音→麻将→二运黑洞踩塔）", 0f, float.MaxValue,
                "完整打通 P3 双神一运夜音、真空波麻将与二运黑洞踩塔。"),
            new(3, 1, "①一运夜音", "P3 一运 · 决战防火墙 + 夜音火水晶 + 暴雷 + 聚爆", 5.0f, 78.0f,
                "跳过开场击倒动画，3秒直入决战防火墙、夜音火水晶分摊分散与经纬聚爆。"),
            new(3, 2, "②真空波麻将", "P3 一运 · 本影爆碎 + 顺逆风真空波 + 1~8号麻将", 77.2f, 113.0f,
                "按顺逆风调整面向，坦克LB3覆盖龙卷风。击退后八人抱团吃风，再按麻将号贴边（约 36 秒/轮）。"),
            new(3, 3, "③二运黑洞踩塔", "P3 二运 · 地震1血 + HDT 4波黑洞 + NoCCHH踩塔冰封", 127.5f, 296.5f,
                "跳过一运，直入收尾暴雷→地震1血、HDT拉线4波黑洞、耳光白洞与NoCCHH踩塔冰封。"),
        ],
        // P4
        [
            new(4, 0, "完整P4", "P4 全流程（三连冰雷→鸳鸯锅→水雷石化眼→放出）", 0f, float.MaxValue,
                "完整打通 P4 凯夫卡说三神合奏与 25% 压血进 P5。"),
            new(4, 1, "①三连真假冰雷", "P4 前半 · 大十字 1/2/3 + 卡奥斯存魔 + 三连冰雷", 1.5f, 54.5f,
                "3秒直入大十字1/2/3、卡奥斯存火水与凯夫卡三连真假冰雷（约 53 秒/轮）。"),
            new(4, 2, "②鸳鸯锅水雷眼", "P4 后半 · 鸳鸯锅 + ABCD水雷 + 2轮石化眼 + 放出", 52.5f, 126.0f,
                "自动预挂1/2轮水雷石化眼与炸弹，3秒直入鸳鸯锅、两轮水雷石化眼与魔法放出。"),
        ],
        // P5
        [
            new(5, 0, "完整P5", "P5 全流程（洪水→交响1→三星→地火→交响2→最终遗弃）", 0f, float.MaxValue,
                "完整打通 P5 魔法少女凯夫卡全流程至最终斩杀。"),
            new(5, 1, "①洪水交响曲1", "P5 · 洪水 2穿1 + 癫狂交响曲 1（正八方/内3外3/AC）", 16.5f, 53.8f,
                "跳过开场4连究极，3秒直入洪水2穿1与癫狂交响曲1（约 37 秒/轮）。"),
            new(5, 2, "②三星踩塔", "P5 · 三星 9塔 3轮踩塔 + 龙卷(内)/地震(外)", 51.5f, 84.0f,
                "跳过前半段，3秒直入三星易伤顺找异/闲人逆找双与风内土外（约 32 秒/轮）。"),
            new(5, 3, "③地火交响曲2", "P5 · 混沌末世 6波地火 + 8人涡旋 + 交响曲 2", 94.5f, 149.0f,
                "3秒直入 6波步进地火、混沌涡旋8人分散与癫狂交响曲2（约 54 秒/轮）。"),
            new(5, 4, "④最终遗弃末世", "P5 压轴 · 最终遗弃末世 4轮即死紫圈顺时针分摊", 147.0f, 192.0f,
                "3秒直入最终狂暴 4轮即死紫圈与 4点起跑顺时针90°分摊（约 45 秒/轮）。"),
        ],
    ];

    internal static readonly UmadP1SliceSpec[] P1Slices =
    [
        new(UmadP1DrillSlice.FullP1, "完整P1", "P1 全流程（开场→15%转P2）", 0f, float.MaxValue,
            "完整打通 P1 全部三轮神像与 DPS 转场检测。"),
        new(UmadP1DrillSlice.Gi1Wave1, "①连线冰火", "1神像① · 连线击退 + 上火下冰", 24.0f, 40.8f,
            "跳过开场死刑，3秒直入 1神像连线击退与真假上火下冰（约 17 秒/轮）。"),
        new(UmadP1DrillSlice.Gi1Wave2, "②激光1毒", "1神像② · 激光补塔 + 1传毒 + 上雷下冰", 36.0f, 56.5f,
            "3秒直入横向激光排队、补踩爆炸塔、1传毒击退与上雷下冰（约 20 秒/轮）。"),
        new(UmadP1DrillSlice.Gi2All, "③2像黑泥", "2神像 · 重力黑泥 + 岩石 + 半场刀 + 2传毒踩泥", 75.5f, 128.8f,
            "自动挂好 2毒，3秒直入 2神像 1外2内放泥、6m岩石、半场刀与4人踩泥（约 53 秒/轮）。"),
        new(UmadP1DrillSlice.Gi3All, "④3像16箭", "3神像 · 方逆16箭头 + 3传毒 + 混乱 + 神像眼", 144.0f, 191.0f,
            "自动挂好 3毒，3秒直入方逆放16箭头、全固定混乱踩箭与紫/黄神像眼（约 47 秒/轮）。"),
    ];

    internal static IReadOnlyList<UmadDrillSliceSpec> GetSlicesForStage(int stage)
        => AllStageSlices[Math.Clamp(stage, 1, 5) - 1];

    internal static UmadDrillSliceSpec GetSliceSpec(int stage, int sliceIndex)
    {
        var list = GetSlicesForStage(stage);
        return sliceIndex >= 0 && sliceIndex < list.Count ? list[sliceIndex] : list[0];
    }

    internal int GetSelectedSlice(int stage)
    {
        var idx = Math.Clamp(stage, 1, 5) - 1;
        var max = AllStageSlices[idx].Length - 1;
        return Math.Clamp(selectedSlices[idx], 0, max);
    }

    internal void SetSelectedSlice(int stage, int sliceIndex)
    {
        var idx = Math.Clamp(stage, 1, 5) - 1;
        var max = AllStageSlices[idx].Length - 1;
        selectedSlices[idx] = Math.Clamp(sliceIndex, 0, max);
    }

    internal UmadDrillSliceSpec GetSelectedSliceSpec(int stage)
        => GetSliceSpec(stage, GetSelectedSlice(stage));

    internal static UmadP1SliceSpec GetP1SliceSpec(UmadP1DrillSlice slice)
    {
        var idx = (int)slice;
        return idx >= 0 && idx < P1Slices.Length ? P1Slices[idx] : P1Slices[0];
    }

    internal void RecordDrillCompletion(UmadP1DrillSlice slice, int mistakeCount, bool loopQueued)
        => RecordDrillCompletion(GetSliceSpec(1, (int)slice), mistakeCount, loopQueued);

    internal void RecordDrillCompletion(UmadDrillSliceSpec spec, int mistakeCount, bool loopQueued)
    {
        if (mistakeCount == 0)
        {
            DrillCleanStreak++;
            LastDrillBanner = loopQueued
                ? $"✓ {spec.ShortLabel} 0失误过关！（连胜 {DrillCleanStreak}）· 2秒后自动换新点名循环…"
                : $"✓ {spec.ShortLabel} 0失误过关！（连胜 {DrillCleanStreak}）";
        }
        else
        {
            DrillCleanStreak = 0;
            LastDrillBanner = loopQueued
                ? $"本轮 {spec.ShortLabel} 失误 {mistakeCount} 次 · 2秒后自动再来一轮…"
                : $"本轮 {spec.ShortLabel} 失误 {mistakeCount} 次";
        }
    }

    internal void ClearDrillBanner() => LastDrillBanner = "";

    internal void ResetAll()
    {
        counts.Clear();
        lockedChoices.Clear();
        LockedSeed = null;
        LastPullSummary = "";
        OnlyStage = false;
        Array.Clear(selectedSlices);
        SkipCountdownOnce = false;
        LastDrillBanner = "";
        DrillCleanStreak = 0;
        for (var s = 1; s <= 5; s++) Manual.ResetStage(s);
    }

    internal void ResetCoverage(int stage)
    {
        if (stage is < 1 or > 5) return;
        foreach (var (key, _) in StageBranches[stage - 1]) counts.Remove(key);
        foreach (var k in lockedChoices.Keys.Where(x => x.Stage == stage).ToArray()) lockedChoices.Remove(k);
    }

    internal UmadStageCoverage GetCoverage(int stage)
    {
        var idx = Math.Clamp(stage, 1, 5) - 1;
        var defs = StageBranches[idx];
        var items = new List<UmadCoverageItem>(defs.Length);
        var seen = 0;
        for (var i = 0; i < defs.Length; i++)
        {
            var c = counts.GetValueOrDefault(defs[i].Key);
            if (c > 0) seen++;
            items.Add(new UmadCoverageItem(defs[i].Key, defs[i].Label, c));
        }
        return new UmadStageCoverage(idx + 1, seen, defs.Length, items);
    }

    private void Hit(string key) => counts[key] = counts.GetValueOrDefault(key) + 1;

    private bool PreferA(string keyA, string keyB, Rng rng)
    {
        var cacheKey = (currentStageContext, currentSeedContext, keyA);
        if (LockedSeed == currentSeedContext && lockedChoices.TryGetValue(cacheKey, out var pinned))
            return pinned == 0;
        var a = counts.GetValueOrDefault(keyA);
        var b = counts.GetValueOrDefault(keyB);
        // A cached decision must leave the encounter RNG at exactly the same position.
        var pickA = a != b ? a < b : rng.Fork(keyA).NextBool();
        lockedChoices[cacheKey] = pickA ? 0 : 1;
        return pickA;
    }

    private int PickLeastIndex(string[] keys, Rng rng)
    {
        var cacheKey = (currentStageContext, currentSeedContext, keys[0]);
        if (LockedSeed == currentSeedContext && lockedChoices.TryGetValue(cacheKey, out var pinned) && pinned < keys.Length)
            return pinned;
        var min = keys.Min(k => counts.GetValueOrDefault(k));
        var tied = new List<int>(keys.Length);
        for (var i = 0; i < keys.Length; i++)
            if (counts.GetValueOrDefault(keys[i]) == min) tied.Add(i);
        var pick = tied[rng.Fork(keys[0]).NextInt(tied.Count)];
        lockedChoices[cacheKey] = pick;
        return pick;
    }

    // ===================== P1 =====================

    internal void ApplyP1(UmadP1FullStateOverrides options, SimWorld world)
    {
        currentStageContext = 1;
        currentSeedContext = world.Rng.Seed;
        if (Mode == UmadPracticeSelectionMode.Random) return;
        var role = world.Party.PlayerRole;
        var isDps = role.IsDps();
        var rng = world.Rng;

        bool? wantTether = ResolveChoice(Manual.P1Gi1Tether, "p1.tether.yes", "p1.tether.no", rng);
        if (wantTether is { } wt) options.Gi1.DpsGetsTether = isDps ? wt : !wt;

        bool? wantStack = ResolveChoice(Manual.P1Gi1Fire, "p1.fire.stack", "p1.fire.spread", rng);
        if (wantStack is { } ws) options.Gi1.Fire1IsStack = ws;

        bool? wantLaser = ResolveChoice(Manual.P1Gi1Laser, "p1.laser.yes", "p1.laser.no", rng);
        if (wantLaser is { } wl)
            options.Gi1.LaserTargets = BuildP1LaserTargets(role, wl, rng);

        bool? wantTrap1 = ResolveChoice(Manual.P1Gi1Trap1, "p1.trap1.yes", "p1.trap1.no", rng);
        if (wantTrap1 is { } wtr)
        {
            var chosen = wtr ? role : PickOtherInGroup(role, rng);
            if (isDps) options.Gi1.Trap1Dps = chosen;
            else options.Gi1.Trap1Support = chosen;
        }

        bool? wantGrav1 = ResolveChoice(Manual.P1Gi2Role, "p1.gi2.grav", "p1.gi2.rock", rng);
        if (wantGrav1 is { } wg1)
        {
            options.Gi2.R1DpsGetsGravity = isDps ? wg1 : !wg1;
            options.Gi2.R2DpsGetsGravity = isDps ? !wg1 : wg1;
        }

        bool? wantSameArrow = ResolveChoice(Manual.P1Gi3Arrows, "p1.arrow.same", "p1.arrow.diff", rng);
        if (wantSameArrow is { } wsa) options.Gi3.DpsGetsDifferent = isDps ? !wsa : wsa;

        bool? wantConfused = ResolveChoice(Manual.P1Gi3Will, "p1.will.conf", "p1.will.sleep", rng);
        if (wantConfused is { } wc) options.Gi3.DpsGetsConfused = isDps ? wc : !wc;

        bool? wantNormalGaze = ResolveChoice(Manual.P1Gi3Gaze, "p1.gaze.normal", "p1.gaze.invert", rng);
        if (wantNormalGaze is { } wng) options.Gi3.GazeInverted = !wng;
    }

    internal void ObserveP1(UmadP1FullState state, PartyRole role)
    {
        var g1 = state.Gi1;
        var g2 = state.Gi2;
        var g3 = state.Gi3;
        var isDps = role.IsDps();

        Hit(g1.IsTethered(role) ? "p1.tether.yes" : "p1.tether.no");
        Hit(g1.Fire1IsStack ? "p1.fire.stack" : "p1.fire.spread");
        Hit(g1.IsLaserTarget(role) ? "p1.laser.yes" : "p1.laser.no");
        var isTrap1 = role == (isDps ? g1.Trap1Dps : g1.Trap1Support);
        Hit(isTrap1 ? "p1.trap1.yes" : "p1.trap1.no");
        Hit(g2.IsR1Gravity(role) ? "p1.gi2.grav" : "p1.gi2.rock");
        var sameArrows = isDps != g3.DpsGetsDifferent;
        Hit(sameArrows ? "p1.arrow.same" : "p1.arrow.diff");
        var confused = isDps == g3.DpsGetsConfused;
        Hit(confused ? "p1.will.conf" : "p1.will.sleep");
        Hit(g3.GazeInverted ? "p1.gaze.invert" : "p1.gaze.normal");

        LastPullSummary =
            $"P1本把：{(g1.IsTethered(role) ? "连线" : "无连线")} / {(g1.Fire1IsStack ? "分摊" : "分散")} / " +
            $"{(g1.IsLaserTarget(role) ? "激光" : "踩塔")} / {(isTrap1 ? "1毒" : "无毒")} · " +
            $"{(sameArrows ? "同向箭" : "异向箭")} / {(confused ? "混乱" : "睡眠")} / {(g3.GazeInverted ? "黄眼" : "紫眼")}";
    }

    private static PartyRole[] BuildP1LaserTargets(PartyRole role, bool includePlayer, Rng rng)
    {
        var same = role.IsDps() ? Dps : Supports;
        var other = role.IsDps() ? Supports : Dps;
        var samePool = rng.Shuffle(same.Where(r => r != role).ToArray());
        var otherPool = rng.Shuffle(other);
        var chosenSame = includePlayer ? new[] { role, samePool[0] } : new[] { samePool[0], samePool[1] };
        return role.IsDps()
            ? [otherPool[0], otherPool[1], chosenSame[0], chosenSame[1]]
            : [chosenSame[0], chosenSame[1], otherPool[0], otherPool[1]];
    }

    // ===================== P2 =====================

    internal void ApplyP2(UmadP2FullStateOverrides options, SimWorld world)
    {
        currentStageContext = 2;
        currentSeedContext = world.Rng.Seed;
        if (Mode == UmadPracticeSelectionMode.Random) return;
        var role = world.Party.PlayerRole;
        var isDps = role.IsDps();
        var rng = world.Rng;

        bool? wantA = ResolveChoice(Manual.P2Group, "p2.group.a", "p2.group.b", rng);
        if (wantA is { } wa)
        {
            var target = wa ? role : PickOtherP2PairRole(role, rng);
            if (isDps) options.Forsaken.DpsStackRole = target;
            else options.Forsaken.SupportStackRole = target;
        }

        bool? wantPastLast = ResolveChoice(Manual.P2LastEnd, "p2.end.past", "p2.end.future", rng);
        if (wantPastLast is { } wp)
        {
            options.Forsaken.EndAttacks[3] = wp ? EndAttack.PastsEnd : EndAttack.FuturesEnd;
            // Ensure the player sees both Past and Future during the 8-tower dance in SmartRotation.
            if (Mode == UmadPracticeSelectionMode.SmartRotation)
            {
                options.Forsaken.EndAttacks[0] = wp ? EndAttack.FuturesEnd : EndAttack.PastsEnd;
                options.Forsaken.EndAttacks[1] = wp ? EndAttack.PastsEnd : EndAttack.FuturesEnd;
            }
        }

        bool? wantWestSafe = ResolveChoice(Manual.P2FirstWing, "p2.wing.west", "p2.wing.east", rng);
        if (wantWestSafe is { } ww) options.FirstWingsEastUnsafe = ww;
    }

    internal void ObserveP2(UmadP2FullState state, PartyRole role)
    {
        var fs = state.Forsaken;
        var stacks = fs.Lockons.Where(kv => kv.Value == LockonId.ForsakenStack).Select(kv => kv.Key).ToList();
        var isA = false;
        if (stacks.Count >= 2)
        {
            var supPair = (PartyRole)(((int)stacks[0] + 2) % 4);
            var dpsPair = (PartyRole)((((int)stacks[1] - 2) % 4) + 4);
            isA = role == stacks[0] || role == stacks[1] || role == supPair || role == dpsPair;
        }
        var pastLast = fs.EndAttacks[3] == EndAttack.PastsEnd;
        Hit(isA ? "p2.group.a" : "p2.group.b");
        Hit(pastLast ? "p2.end.past" : "p2.end.future");
        Hit(state.FirstWingsEastUnsafe ? "p2.wing.west" : "p2.wing.east");

        LastPullSummary =
            $"P2本把：{(isA ? "A组(踩1238)" : "B组(踩4567)")} · 8塔后{(pastLast ? "过去留A" : "未来穿C")} · 单翼{(state.FirstWingsEastUnsafe ? "躲西" : "躲东")}";
    }

    private static PartyRole PickOtherP2PairRole(PartyRole role, Rng rng)
    {
        var partner = role.IsDps()
            ? (PartyRole)((((int)role - 2) % 4) + 4)
            : (PartyRole)(((int)role + 2) % 4);
        var group = role.IsDps() ? Dps : Supports;
        var others = group.Where(r => r != role && r != partner).ToArray();
        return others[rng.NextInt(others.Length)];
    }

    // ===================== P3 =====================

    internal void ApplyP3(UmadP3FullStateOverrides options, SimWorld world)
    {
        currentStageContext = 3;
        currentSeedContext = world.Rng.Seed;
        if (Mode == UmadPracticeSelectionMode.Random) return;
        var role = world.Party.PlayerRole;
        var rng = world.Rng;

        if (Mode == UmadPracticeSelectionMode.Manual)
        {
            options.PlayerElement = Manual.P3Element;
            options.PlayerWind = Manual.P3Wind;
            if (Manual.P3PlayerNumber is >= 1 and <= 8) options.PlayerNumber = Manual.P3PlayerNumber;
            options.PlayerBlackHoleLine = Manual.P3BlackHoleLine switch
            {
                P3LineChoice.Line1 => 1,
                P3LineChoice.Line2 => 2,
                P3LineChoice.Line3 => 3,
                _ => null,
            };
            options.FirstSlap = Manual.P3FirstSlap switch
            {
                TriChoice.A => ActionId.SlapHappy_Left,
                TriChoice.B => ActionId.SlapHappy_Right,
                _ => null,
            };
            if (Manual.P3StompOrder != TriChoice.Auto)
            {
                var wantPlayerStackFirst = Manual.P3StompOrder == TriChoice.A;
                options.SupportsStackFirst = role.IsDps() ? !wantPlayerStackFirst : wantPlayerStackFirst;
            }
            return;
        }

        // SmartRotation for P3
        options.PlayerElement = PreferA("p3.elem.fire", "p3.elem.stack", rng)
            ? P3PlayerElementOverride.Fire
            : (rng.NextBool() ? P3PlayerElementOverride.Water : P3PlayerElementOverride.None);
        options.PlayerWind = PreferA("p3.wind.head", "p3.wind.tail", rng)
            ? P3PlayerWindOverride.Headwind
            : P3PlayerWindOverride.Tailwind;

        var lineIdx = PickLeastIndex(["p3.bh.line1", "p3.bh.line2", "p3.bh.line3"], rng);
        options.PlayerBlackHoleLine = lineIdx + 1;

        var wantStackFirst = PreferA("p3.stomp.stack", "p3.stomp.tower", rng);
        options.SupportsStackFirst = role.IsDps() ? !wantStackFirst : wantStackFirst;
    }

    internal void ObserveP3(UmadP3FullState state, PartyRole role)
    {
        var hasFire = state.HasFire(role);
        Hit(hasFire ? "p3.elem.fire" : "p3.elem.stack");
        var headwind = state.Winds[role] == Wind.Headwind;
        Hit(headwind ? "p3.wind.head" : "p3.wind.tail");

        var bhSlot = Array.IndexOf(state.BlackHole.Roles.List, role);
        var line = bhSlot is 0 or 3 or 4 ? 1 : bhSlot is 1 or 5 or 7 ? 2 : 3;
        Hit(line == 1 ? "p3.bh.line1" : line == 2 ? "p3.bh.line2" : "p3.bh.line3");

        var supStackFirst = !state.BlackHole.StackTargets[0].IsDps();
        var youStackFirst = role.IsDps() != supStackFirst;
        Hit(youStackFirst ? "p3.stomp.stack" : "p3.stomp.tower");

        var num = 0;
        for (var i = 0; i < state.Numbers.Count; i++)
            if (state.Numbers[i] == role) { num = i + 1; break; }

        LastPullSummary =
            $"P3本把：{(hasFire ? "火点名" : state.HasWater(role) ? "水点名" : "无水火")} / {(headwind ? "混沌之风(背对)" : "混沌之逆风(面对)")} / " +
            $"{num}号麻将 / 黑洞{line}号土 / {(youStackFirst ? "先分摊后塔" : "先塔后分摊")}";
    }

    // ===================== P4 =====================

    internal void ApplyP4(UmadP4FullStateOverrides options, SimWorld world)
    {
        currentStageContext = 4;
        currentSeedContext = world.Rng.Seed;
        if (Mode == UmadPracticeSelectionMode.Random) return;
        var role = world.Party.PlayerRole;
        var rng = world.Rng;
        var ks = options.KefkaSays;

        bool? wantBeyondDeath = ResolveChoice(Manual.P4FloodDebuff, "p4.flood.bd", "p4.flood.af", rng);
        if (wantBeyondDeath is { } wbd)
            ks.Wave3 = BuildRoleListWithPlayerAt(role, wbd ? 0 : 1, rng);

        bool? wantFloodTrue = ResolveChoice(Manual.P4FloodTruth, "p4.flood.true", "p4.flood.fake", rng);
        if (wantFloodTrue is { } wft) ks.ExdeathCast4Real = wft;

        bool? wantEye = ResolveChoice(Manual.P4Gaze1Role, "p4.gaze.eye", "p4.gaze.crowd", rng);
        bool? wantGaze1True = ResolveChoice(Manual.P4Gaze1Truth, "p4.gaze.true", "p4.gaze.fake", rng);
        bool? wantBombTrue = ResolveChoice(Manual.P4AccelBomb, "p4.bomb.true", "p4.bomb.fake", rng);

        if (wantGaze1True is { } wg1)
        {
            ks.ExdeathCast1Real = wg1;
            if (Mode == UmadPracticeSelectionMode.SmartRotation)
                ks.ExdeathCast2 = ExdeathCast2Mode.OppositeTo1;
        }

        // Place player in Wave1: slot 0 = Eye + 51s Bomb (uses Wave1True), slot 2/3 = Lightning/Water (crowd in Wave1, Bomb in Wave2).
        if (wantEye is true)
        {
            ks.Wave1 = BuildRoleListWithPlayerAt(role, 0, rng);
            if (wantBombTrue is { } wb && wantGaze1True is null)
                ks.ExdeathCast1Real = wb;
        }
        else if (wantEye is false)
        {
            // Crowd in Wave1 (slot 2 or 3) -> becomes Wave2 slot 0 or 1 (gets Wave2 Bomb!).
            ks.Wave1 = BuildRoleListWithPlayerAt(role, rng.NextBool() ? 2 : 3, rng);
            if (wantBombTrue is { } wb)
                ks.ExdeathCast2 = wb ? ExdeathCast2Mode.Real : ExdeathCast2Mode.Fake;
        }
        else if (wantBombTrue is { } wb)
        {
            ks.Wave1 = BuildRoleListWithPlayerAt(role, 0, rng);
            ks.ExdeathCast1Real = wb;
        }
    }

    internal void ObserveP4(UmadP4FullState state, PartyRole role)
    {
        var ks = state.KefkaSays;
        var w3Idx = Array.IndexOf(ks.Wave3.List, role);
        var hasBd = w3Idx >= 0 && w3Idx % 2 == 0;
        Hit(hasBd ? "p4.flood.bd" : "p4.flood.af");
        Hit(ks.Wave4True ? "p4.flood.true" : "p4.flood.fake");

        var isEye1 = role == ks.Wave1[0] || role == ks.Wave1[4];
        var isEye2 = role == ks.Wave2[0] || role == ks.Wave2[4];
        Hit(isEye1 || isEye2 ? "p4.gaze.eye" : "p4.gaze.crowd");
        if (isEye1) Hit(ks.Wave1True ? "p4.gaze.true" : "p4.gaze.fake");
        else if (isEye2) Hit(ks.Wave2True ? "p4.gaze.true" : "p4.gaze.fake");
        else Hit(ks.Wave1True ? "p4.gaze.true" : "p4.gaze.fake");

        var bombReal = ks.BombFor(role)?.IsTrue;
        if (bombReal is { } br) Hit(br ? "p4.bomb.true" : "p4.bomb.fake");

        LastPullSummary =
            $"P4本把：{(hasBd ? "超越死亡" : "亚拉戈")} / 锅{(ks.Wave4True ? "真" : "假")} · " +
            $"{(isEye1 ? "1轮石化眼" : isEye2 ? "2轮石化眼" : "人群")} · 炸弹{(bombReal == true ? "真停手" : "假移动")}";
    }

    private static PartyRole[] BuildRoleListWithPlayerAt(PartyRole role, int offsetWithinHalf, Rng rng)
    {
        var supList = rng.Shuffle(Supports).ToList();
        var dpsList = rng.Shuffle(Dps).ToList();
        var list = role.IsDps() ? dpsList : supList;
        var cur = list.IndexOf(role);
        if (cur >= 0 && cur != offsetWithinHalf)
            (list[cur], list[offsetWithinHalf]) = (list[offsetWithinHalf], list[cur]);
        return [.. supList, .. dpsList];
    }

    // ===================== P5 =====================

    internal void ApplyP5(UmadP5FullStateOverrides options, SimWorld world)
    {
        currentStageContext = 5;
        currentSeedContext = world.Rng.Seed;
        if (Mode == UmadPracticeSelectionMode.Random) return;
        var role = world.Party.PlayerRole;
        var rng = world.Rng;

        bool? wantCw = ResolveChoice(Manual.P5FloodRotation, "p5.flood.cw", "p5.flood.ccw", rng);
        if (wantCw is { } cw) options.Flood.RotationClockwise = cw;

        if (!role.IsTank())
        {
            bool? wantHoly = ResolveChoice(Manual.P5Orch1Holy, "p5.orch.holy", "p5.orch.in", rng);
            if (wantHoly is { } wh) options.Orchestra1PlayerWave1Holy = wh;
        }

        CelestriadDebuff? wantDebuff = Mode == UmadPracticeSelectionMode.Manual
            ? Manual.P5CelestriadDebuff switch
            {
                P5CelestriadChoice.Fire => CelestriadDebuff.Fire,
                P5CelestriadChoice.Ice => CelestriadDebuff.Ice,
                P5CelestriadChoice.Lightning => CelestriadDebuff.Lightning,
                P5CelestriadChoice.Free => CelestriadDebuff.Free,
                _ => null,
            }
            : PickLeastIndex(["p5.cel.fire", "p5.cel.ice", "p5.cel.light", "p5.cel.free"], rng) switch
            {
                0 => CelestriadDebuff.Fire,
                1 => CelestriadDebuff.Ice,
                2 => CelestriadDebuff.Lightning,
                _ => CelestriadDebuff.Free,
            };
        if (wantDebuff is { } wd)
        {
            options.Celestriad.Debuff.Mine = wd;
            options.Celestriad.Debuff[role] = wd;
        }

        bool? wantAero1 = ResolveChoice(Manual.P5CelestriadSet1, "p5.cel.aero", "p5.cel.earth", rng);
        if (wantAero1 is { } wa)
        {
            options.Celestriad.Set1 = wa ? CatastrophicVariantOverride.Aero : CatastrophicVariantOverride.Earth;
            if (Mode == UmadPracticeSelectionMode.SmartRotation)
                options.Celestriad.Set3 = wa ? CatastrophicVariantOverride.Earth : CatastrophicVariantOverride.Aero;
        }
    }

    internal void ObserveP5(UmadP5FullState state, PartyRole role)
    {
        Hit(state.Flood.RotationClockwise ? "p5.flood.cw" : "p5.flood.ccw");
        if (!role.IsTank())
            Hit(state.Orchestra1Wave1Holy.Contains(role) ? "p5.orch.holy" : "p5.orch.in");

        var elem = state.Celestriad.PlayerDebuffElement[role];
        var celKey = elem == CelestriadElement.Fire ? "p5.cel.fire"
            : elem == CelestriadElement.Ice ? "p5.cel.ice"
            : elem == CelestriadElement.Lightning ? "p5.cel.light"
            : "p5.cel.free";
        Hit(celKey);

        if (state.Celestriad.AeroVariant[0] == CatastrophicChoice.Aero || state.Celestriad.AeroVariant[2] == CatastrophicChoice.Aero)
            Hit("p5.cel.aero");
        if (state.Celestriad.AeroVariant[0] == CatastrophicChoice.Earth || state.Celestriad.AeroVariant[2] == CatastrophicChoice.Earth)
            Hit("p5.cel.earth");

        var celLabel = elem == CelestriadElement.Fire ? "火易伤"
            : elem == CelestriadElement.Ice ? "冰易伤"
            : elem == CelestriadElement.Lightning ? "雷易伤"
            : "无易伤闲人";
        var set1Label = state.Celestriad.AeroVariant[0] == CatastrophicChoice.Aero ? "龙卷(内)" : "地震(外)";
        LastPullSummary =
            $"P5本把：洪水{(state.Flood.RotationClockwise ? "顺时针" : "逆时针")} · 三星{celLabel}({set1Label})";
    }

    // ===================== Helpers =====================

    private bool? ResolveChoice(TriChoice manual, string keyA, string keyB, Rng rng)
    {
        if (Mode == UmadPracticeSelectionMode.Manual)
            return manual switch { TriChoice.A => true, TriChoice.B => false, _ => null };
        return PreferA(keyA, keyB, rng);
    }

    private static PartyRole PickOtherInGroup(PartyRole role, Rng rng)
    {
        var group = role.IsDps() ? Dps : Supports;
        var others = group.Where(r => r != role).ToArray();
        return others[rng.NextInt(others.Length)];
    }
}
