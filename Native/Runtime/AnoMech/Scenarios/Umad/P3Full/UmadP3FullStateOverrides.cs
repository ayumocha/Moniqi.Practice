using System;

namespace AnoMech.Scenarios.Umad.P3Full;

public enum BlackHoleTetherPriority
{
    Random = 0,
    DhtMtFirst = 1,
    DhtStFirst = 2,
    Dtn = 3,
    Tnd = 4,
    Tdh = 5,
    Hdt = 6,
    Htd = 7,
}

public enum P3TankTargetBoss
{
    Exdeath = 0,
    Chaos = 1,
}

public enum P3ThunderSoloTank
{
    Mt = 0,
    St = 1,
}

public enum P3ThunderSwapOrder
{
    MtThenSt = 0,
    StThenMt = 1,
}

public enum P3TankLbUser
{
    Mt = 0,
    St = 1,
}

public enum P3PlayerElementOverride
{
    Auto = 0,
    Fire = 1,
    Water = 2,
    None = 3,
}

public enum P3PlayerWindOverride
{
    Auto = 0,
    Headwind = 1,
    Tailwind = 2,
}

public sealed class UmadP3FullStateOverrides
{
    public const float DefaultBossFollowStopOffset = 2.0f;
    public const float MinBossFollowStopOffset = 0.0f;
    public const float MaxBossFollowStopOffset = 4.0f;
    public const float DefaultBossFollowChaseOffset = 2.6f;
    public const float MinBossFollowChaseOffset = 0.6f;
    public const float MaxBossFollowChaseOffset = 4.6f;

    public bool? FireFirst { get; set; }
    public bool? LongitudinalFirst { get; set; }
    public int? FireSpot { get; set; }
    public bool? Clockwise { get; set; }
    public int? StartSpot { get; set; }
    internal UmadAssignments? Assignments { get; set; }
    public int? PlayerNumber { get; set; }
    public P3PlayerElementOverride PlayerElement { get; set; } = P3PlayerElementOverride.Auto;
    public P3PlayerWindOverride PlayerWind { get; set; } = P3PlayerWindOverride.Auto;
    public int? PlayerBlackHoleLine { get; set; }
    public bool? PlayerAccretion { get; set; }
    public uint? FirstSlap { get; set; }
    public bool? SupportsStackFirst { get; set; }
    public BlackHoleTetherPriority TetherPriority { get; set; } = BlackHoleTetherPriority.Hdt;
    public P3TankTargetBoss Decisive1MtBoss { get; set; } = P3TankTargetBoss.Exdeath;
    public P3TankTargetBoss Decisive2MtBoss { get; set; } = P3TankTargetBoss.Chaos;
    public P3ThunderSoloTank Thunder1Solo { get; set; } = P3ThunderSoloTank.Mt;
    public P3ThunderSwapOrder Thunder2Swap { get; set; } = P3ThunderSwapOrder.MtThenSt;
    public P3ThunderSwapOrder Thunder3Swap { get; set; } = P3ThunderSwapOrder.MtThenSt;
    public P3ThunderSoloTank Thunder4Solo { get; set; } = P3ThunderSoloTank.St;
    public P3ThunderSwapOrder Thunder5Swap { get; set; } = P3ThunderSwapOrder.StThenMt;
    public P3TankLbUser TankLbUser { get; set; } = P3TankLbUser.Mt;
    public float BossFollowStopOffset { get; set; } = DefaultBossFollowStopOffset;
    public float BossFollowChaseOffset { get; set; } = DefaultBossFollowChaseOffset;

    public static float ClampBossFollowStopOffset(float value)
        => Math.Clamp(MathF.Round(value * 10f) / 10f, MinBossFollowStopOffset, MaxBossFollowStopOffset);

    public static float ClampBossFollowChaseOffset(float value)
        => Math.Clamp(MathF.Round(value * 10f) / 10f, MinBossFollowChaseOffset, MaxBossFollowChaseOffset);
}
