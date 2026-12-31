using System;
using AnoMech.Band;

namespace AnoMech.Multiplayer;

internal sealed record BandPlanMessage(Plan Plan) : MpMessage, IHostOnlyMessage;
internal sealed record BandIncidentMessage(Guid Pull, Incident Item) : MpMessage, IHostOnlyMessage;

public sealed partial class MultiplayerManager
{
    internal bool SharePlan(Plan plan)
    {
        if (!InSession || !IsHost || !IsConnected || !plan.Valid) return false;
        _ = Send(new BandPlanMessage(plan with { Name = "绝妖星" }));
        return true;
    }
    internal void SendIncident(Incident item)
    {
        if (InSession && IsHost && Session.PullId != Guid.Empty && item.Valid)
            _ = Send(new BandIncidentMessage(Session.PullId, item));
    }
}
