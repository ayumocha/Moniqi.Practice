namespace AnoMech.Scenarios.Umad;

internal static class UmadLogMarkers
{
    internal static (int Phase, float Offset) Origin(uint action) => action switch
    {
        UmadConstants.ActionId.UltimateEmbrace => (2, 7.23f),
        UmadConstants.ActionId.KefkaP3Enter => (3, .27f),
        UmadConstants.ActionId.KefkaSays => (4, P4Full.UmadP4FullScenario.PreKefkaSaysOffsetSec + 1.45f),
        UmadConstants.ActionId.ChainUltimaCast => (5, P5Full.UmadP5FullScenario.PreTargetableDurationSec + 3.12f),
        _ => default
    };
}
