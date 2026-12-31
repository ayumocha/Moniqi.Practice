using AnoMech.Core.Combat;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad;

internal sealed partial class UmadRun
{
    public uint? GroupSource(float impact) =>
        Stage == 3 && impact - StageStart + ReferenceOffset is >= 113 and <= 140 or >= 215 and <= 222
            ? UmadConstants.BNpcBaseId.Exdeath : null;

    public bool SaveSupport(float now, PartyRole role, uint action)
    {
        var at = now - StageStart + ReferenceOffset;
        if (Stage == 5) at -= P5Full.UmadP5FullScenario.PreTargetableDurationSec;
        return (Stage, action) switch
        {
            (3, 36920 or 36923 or 36927 or 36935) => at < (role == PartyRole.OffTank ? 105 : 128),
            (3, 16471 or 16160) => at < 66,
            (3, 7535) => at is >= 80 and < 105,
            (3, 24310) => at < 104,
            (3, 24298) => at is >= 80 and < 105,
            (3, 3634) => at < 110,
            (4, 24298) => at is >= 56 and < 89,
            (5, 3634 or 25754) => at < 46,
            (5, 7535) => at is >= 19 and < 41,
            // Leave Benediction for the first Accretion cleanse, after the initial group recovery.
            (3, 140) => at < 143.25f,
            // Save Tetragrammaton for the second Accretion target and the last crust carrier before White Hole.
            (3, 3570) => at is >= 128 and < 148.6f or >= 188 and < 241,
            (3, 24302) => at is >= 77 and < 141,
            (3, 16536) => at is >= 96 and < 140,
            (5, 16889 or 16012 or 7405) => at is >= 109 and < 173,
            (5, 7531) => at is >= 116 and < 138,
            (5, 16471 or 16160 or 3540 or 7388 or 16536 or 7560) => at is >= 109 and < 153,
            (5, 24310) => at < 153,
            (5, 24298) => at is >= 120 and < 153,
            _ => false
        };
    }

    public PartySupportPlan SupportPlan(float now, PartyRole role, uint job)
    {
        var at = now - StageStart + ReferenceOffset;
        if (Stage == 1) return OpenerSupport(at, role, job);
        if (Stage == 5) at -= P5Full.UmadP5FullScenario.PreTargetableDurationSec;
        PartySupportPlan pick = (Stage, job, at) switch
        {
            // Ultimate Embrace and Forsaken
            (2, 40, >= 5 and < 8) => new(24302, 24299),
            (2, 40, >= 8 and < 12) => new(24298),
            (2, 40, >= 18 and < 21) => new(24298),
            (2, 28, >= 19 and < 23) => new(16542, 37013),
            (2, 40, >= 21 and < 25) => new(24310, 24311),
            (2, 24, >= 24 and < 27) => new(37011),
            (2, 40, >= 29 and < 32) => new(24299, 24302),
            (2, 24, >= 29 and < 32) => new(3571, 16534),
            (2, 40, >= 51 and < 56) => new(24298, 24302),
            (2, 24, >= 55 and < 62) => new(3571, 16534, 37010),
            (2, 40, >= 59 and < 62) => new(24299),
            (2, 40, >= 83 and < 88) => new(24298, 24299),
            (2, 24, >= 85 and < 92) => new(3571, 16534, 37010),
            (2, 40, >= 163 and < 169) => new(24310, 24311, 24298),
            (2, 24, >= 163 and < 169) => new(37011, 3571, 16534),

            // Twins, vacuum wave and limit cut
            (3, 24, >= 241 and < 245) => new(3571, 16534, 37010),
            (3, 40, >= 241 and < 245) => new(24302, 24299),
            (3, 24, >= 141 and < 146) => new(16536, 16534, 124),
            (3, 40, >= 141 and < 146) => new(24302, 24298, 24286),
            (3, 32, >= 67 and < 74) => new(16471),
            (3, 37, >= 67 and < 74) => new(16160),
            (3, 40, >= 104 and < 108) => new(24310, 24298),
            (3, 40, >= 65 and < 70) => new(24299, 24298),
            (3, 24, >= 71 and < 77) => new(3571, 16534),
            (3, 40, >= 86 and < 90) => new(24302),
            (3, 24, >= 87 and < 91) => new(16534, 3571, 37010),
            (3, 40, >= 90 and < 93) => new(24298),
            (3, 24, >= 91 and < 96) => new(37011),
            (3, 40, >= 93 and < 101) => new(24311, 24298, 24310),
            (3, 24, >= 98 and < 103) => new(3571, 16534),
            (3, 24, >= 107 and < 122) => new(3571, 16534, 37010),
            (3, 40, >= 108 and < 121) => new(24298, 24299, 24302),

            // Grand Cross and Death Bolt
            (4, 24, >= 24 and < 29) => new(3571, 16534),
            (4, 40, >= 30 and < 34) => new(24298, 24311),
            (4, 24, >= 33 and < 38) => new(37010, 3571),
            (4, 40, >= 34 and < 38) => new(24299),
            (4, 24, >= 39.9f and < 52) => new(37011, 16534, 3571),
            (4, 40, >= 40 and < 51) => new(24310, 24299, 24302),
            (4, 40, >= 67 and < 77) => new(24298, 24299, 24302),
            (4, 24, >= 67 and < 77) => new(16534, 3571, 37010),
            (4, 40, >= 90 and < 95) => new(24298, 24310),
            (4, 40, >= 95 and < 102) => new(24298, 24299, 24302),
            (4, 24, >= 97 and < 102) => new(16534, 3571, 37010),

            // Ultima, orchestra and Celestriad
            (5, 23, >= 174 and < 178) => new(7405),
            (5, 31, >= 174 and < 178) => new(16889),
            (5, 38, >= 174 and < 178) => new(16012),
            (5, 40, >= 154 and < 160) => new(24310, 24298, 24302),
            (5, 24, >= 160 and < 190) => new(3571, 16534, 37010),
            (5, 40, >= 160 and < 190) => new(24298, 24299, 24286),
            (5, 40, >= 85 and < 89) => new(24311, 24298),
            (5, 40, >= 26 and < 31) => new(24299, 24302),
            (5, 24, >= 26 and < 31) => new(37011, 3571, 16534),
            (5, 40, >= 45 and < 50) => new(24310, 24298, 24299),
            (5, 24, >= 45 and < 52) => new(37010, 16534, 3571),
            (5, 32, >= 46 and < 50) => new(3634, 25754),
            (5, 32, >= 66 and < 73) => new(16471),
            (5, 37, >= 66 and < 73) => new(16160),
            (5, 40, >= 74 and < 85) => new(24298, 24299, 24302),
            (5, 24, >= 76 and < 92) => new(16534, 3571, 37010),
            _ => default
        };
        return pick with
        {
            RestoreMana = true,
            TankRecovery = Stage switch
            {
                3 when at is >= 241 and < 245 => 45,
                3 when at is >= 245 and < 252 => role == PartyRole.ShieldHealer ? 70 : 100,
                5 when at is >= 138 and < 152 => 65,
                _ => 0
            },
            PrioritizeCleanse = Stage == 3 && at is >= 143.25f and < 156,
            // Delay the 15s tank cooldown so it also covers the first role stack.
            HoldMajor = Stage == 5 && at is >= 32 and < 36.4f,
            HoldVeil = Stage == 3 && at < 92 || Stage == 4 && at < 65,
            Reserve = job == 40 && (at < 38 || Stage == 3 && at is >= 51 and < 106 or >= 211 and < 241 || Stage == 4 && at is >= 45 and < 94 || Stage == 5 && at is >= 56 and < 74 or >= 125 and < 154) ? 1 : 0,
            Shield = Stage switch
            {
                2 => at is >= 5 and < 12 or >= 18 and < 30 or >= 31 and < 42 or >= 49 and < 65 or >= 78 and < 110 or >= 126 and < 134 or >= 154 and < 169,
                // Stop preparing shields before Accretion. Clearing both players together overlaps Earthquakes.
                3 => at is >= 50 and < 59 or >= 68 and < 76 or >= 84 and < 100 or >= 108 and < 117 or >= 129 and < 134 or >= 156 and < 165 or >= 211 and < 220,
                4 => at is >= 20 and < 39 or >= 42 and < 52 or >= 58 and < 111,
                5 => at is >= 1 and < 12 or >= 21 and < 32 or >= 36 and < 55 or >= 64 and < 78 or >= 85 and < 100 or >= 137 and < 160,
                _ => false
            },
            Recover = Stage switch
            {
                2 => at is >= 2 and < 17 or >= 29 and < 116 or >= 133 and < 171,
                3 => at is >= 30 and < 178 or >= 212 and < 222 or >= 241,
                4 => at is >= 23 and < 114,
                5 => at >= 1,
                _ => false
            }
        };
    }

    internal static PartySupportPlan OpenerSupport(float at, PartyRole role, uint job)
    {
        // Keep one Reprisal and Feint for Judgment rather than overlapping the pair on the statues.
        bool save = at is >= 30 and < 58 && role is PartyRole.OffTank or PartyRole.MeleeDpsB;
        bool veil = at is >= 30 and < 58 or >= 160 and < 210;
        bool heal = at is >= 39.37f and < 52.5f or >= 57 and < 72;
        PartySupportPlan pick = (job, at) switch
        {
            // Personal cooldowns for the laser and the second set of puddles.
            (25, >= 34 and < 43.6f or >= 118 and < 124) => new(157),
            (20 or 22 or 23 or 30 or 31 or 34 or 38 or 39 or 41, >= 120.2f and < 124) => new(7541),

            // First statue. Layer Kerachole, Panhaima and Holos, then recover after towers.
            (40, >= 33 and < 36) => new(24298),
            (40, >= 36 and < 39.4f) => new(24311),
            (40, >= 39.4f and < 41) => new(24310, Recover: true),
            (24, >= 37 and < 40) => new(37011),
            (40, >= 48.2f and < 51) => new(24299, Recover: true),
            (24, >= 48.3f and < 50.8f) => new(3571, 16534, Recover: true),
            (28, >= 48.3f and < 50.8f) => new(16543, 3583, Recover: true),
            (40, >= 62 and < 64) => new(24298, Recover: true),

            // Second statue. Leave instant heals available for movement after the knockback.
            (40, >= 89.3f and < 92) => new(24299),
            (40, >= 112 and < 115) => new(24302),
            (40, >= 116 and < 120) => new(24298),
            (24, >= 112 and < 115) => new(37010),
            (24, >= 120.2f and < 124.5f) => new(16534, 3571),
            (28, >= 109 and < 112) => new(16542),
            (28, >= 115 and < 119) => new(16537, 16538),
            (28, >= 120.2f and < 124.5f) => new(16543, 3583, 37013),
            (40, >= 120.2f and < 124.5f) => new(24299),

            // Third statue. Refresh protection during arrows and top up before the last pair.
            (40, >= 163 and < 168.7f) => new(24311),
            (40, >= 181.4f and < 185) => new(24302),
            (24, >= 171 and < 174.4f) => new(37011),
            (24, >= 181.4f and < 185) => new(3571, 16534),
            _ => new(HoldDebuff: save, HoldVeil: veil, Recover: heal)
        };
        return pick with
        {
            HoldRampart = role == PartyRole.MainTank && at is >= 145 and < 211,
            Reserve = job == 40 && at is >= 0 and < 34 or >= 52 and < 63 or >= 70 and < 88 or >= 100 and < 117 ? 1 : 0,
            Shield = at is >= 54 and < 63.8f or >= 81 and < 88.6f or >= 102 and < 107 or >= 113 and < 119
                or >= 124 and < 133.6f or >= 162 and < 168.7f or >= 182 and < 188,
            Recover = pick.Recover || at is >= 89 and < 93.5f or >= 107.2f and < 128 or >= 131 and < 146 or >= 168 and < 188.3f
        };
    }
}
