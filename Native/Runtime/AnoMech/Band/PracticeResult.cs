using System;
using System.Linq;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Band;

internal enum RoundEnd { Unknown, Drill, Phase, Victory, Wipe, Enrage, Gate, Stopped, Interrupted }

internal sealed record RoundResult(Guid Id, RoundEnd End, int Start, int Stage, int Slice, float Duration,
    int Count, bool Room, string Detail)
{
    // A value field preserves record equality across room serialization.
    public int? PracticeReduction { get; init; }
    public int? AiTankReduction { get; init; }
    public string Enmity { get; init; } = "";
    private bool ValidEnmity => Enmity is { Length: <= 10319 } && !Enmity.Contains('\r') &&
        Enmity.Split('\n') is { Length: <= 80 } lines && lines.All(s => s.Length <= 128);
    internal bool Valid => Moniqi.Control.Protocol.AiBonusSettings.ValidReduction(PracticeReduction) &&
        Moniqi.Control.Protocol.AiBonusSettings.ValidReduction(AiTankReduction) && ValidEnmity && Id != Guid.Empty && End is >= RoundEnd.Drill and <= RoundEnd.Interrupted &&
        Start is >= 1 and <= 5 && Stage >= Start && Stage <= 5 && Slice >= 0 &&
        Slice < UmadPracticeDirector.GetSlicesForStage(Start).Count && Duration is >= 0 and <= 7200 &&
        Count is >= 0 and <= 256 && Detail is { Length: <= 240 };
    internal bool Finished => End is RoundEnd.Drill or RoundEnd.Phase or RoundEnd.Victory;
    internal string Title => End switch
    {
        RoundEnd.Drill => "机制练习结束",
        RoundEnd.Phase => $"P{Stage} 阶段完成",
        RoundEnd.Victory => Start == 1 ? "绝妖星通关" : $"从 P{Start} 练至通关",
        RoundEnd.Wipe => "全队倒下",
        RoundEnd.Enrage => "首领狂暴",
        RoundEnd.Gate => "未满足过阶段条件",
        RoundEnd.Interrupted => "练习中断",
        _ => "手动结束"
    };
    internal string Entry => Slice > 0 ? $"P{Start} · {UmadPracticeDirector.GetSliceSpec(Start, Slice).ShortLabel}" :
        Start == Stage ? $"P{Start}" : $"P{Start} – P{Stage}";
    internal string Explanation => Detail.Length > 0 ? Detail : End switch
    {
        RoundEnd.Drill => "已到本段终点。要继续打后续机制，请选择整阶段或连续开荒。",
        RoundEnd.Phase => "已达到所选阶段目标。",
        RoundEnd.Interrupted => "未取得完整结算，已保留收到的记录。",
        RoundEnd.Stopped => "本轮由玩家结束，不计作团灭。",
        _ => ""
    };
    internal static string Clock(float seconds)
    {
        var time = (int)Math.Max(0, seconds);
        return $"{time / 60:00}:{time % 60:00}";
    }
    internal static RoundEnd Resolve(bool cleared, bool drill, int slice, bool wipe, string? failure, bool interrupted)
        => cleared ? RoundEnd.Victory : wipe ? RoundEnd.Wipe :
            failure != null ? failure.Contains("狂暴", StringComparison.Ordinal) ? RoundEnd.Enrage : RoundEnd.Gate :
            drill ? slice == 0 ? RoundEnd.Phase : RoundEnd.Drill :
            interrupted ? RoundEnd.Interrupted : RoundEnd.Stopped;
}

internal record PullReview(DateTime Date, string Plan, Incident[] Deaths, string[] Timing)
{
    public RoundResult? Result { get; init; }
    public int MySeat { get; init; } = -1;
    public string[] Splits { get; init; } = [];
    public int Humans { get; init; }
    public bool Protected { get; init; }
    public bool Assisted { get; init; }
    public float Speed { get; init; } = 1;
    internal int Personal => MySeat < 0 ? 0 : Deaths.Count(i => i.Seat == MySeat);
    internal bool Complete => Result == null || Result.Count == Deaths.Length;
    internal bool Clean => Result is { Finished: true, Count: 0 } && Complete;
    internal string Summary => Result == null ? $"{Deaths.Length} 条旧记录" :
        $"{Result.Entry}  ·  {Result.Title}  {RoundResult.Clock(Result.Duration)}  ·  " +
        (!Complete ? "记录未齐" : Clean ? "零失误" : $"{Deaths.Length} 条记录");
}
