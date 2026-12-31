#nullable enable
using System;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Combat;

internal static class ResurrectionPresentation
{
    internal static void Preload(uint action)
    {
        (ushort Id, string Key) release = action switch
        {
            125 => (454, "magic/cnj_white/raise"),
            173 => (518, "magic/swl_summon/ressurection"),
            3603 => (3866, "magic/2gl_astro/mgc010"),
            7523 => (5167, "magic/2rp_redmage/mgc011"),
            24287 => (8301, "magic/2ff_sage/mgc004"),
            _ => default
        };
        if (release.Id == 0) return;
        try { Natives.TimelinePreload?.Preload([(ActionTimelineId.Revive, "normal/revive"), release], "Resurrection"); }
        catch (Exception e) { DiagnosticLog.Warn($"[Resurrection] Timeline preload failed: {e.Message}"); }
    }

    // Broadcast once from the authority. The client timeline owns both the rise VFX and its sound.
    internal static void PlayRise(SimCharacter actor, Action<Action> scheduleProbe)
    {
        try
        {
            var life = actor.LifeRevision;
            actor.PlayActionTimeline(ActionTimelineId.Revive);
            scheduleProbe(() =>
            {
                if (!actor.IsActive || actor.Dead || actor.LifeRevision != life) return;
                try
                {
                    if (actor.Proxy is IActionTimelineReadback reader && reader.TryReadActionTimeline(ActionTimelineId.Revive, out var row))
                        Plugin.Log?.Information($"[Resurrection] Rise {actor.GetType().Name} timeline=77 present={row.Present} timestamp={row.Timestamp:F3}");
                }
                catch (Exception e) { DiagnosticLog.Warn($"[Resurrection] Rise readback failed: {e.Message}"); }
            });
        }
        catch (Exception e) { DiagnosticLog.Warn($"[Resurrection] Rise playback failed: {e.Message}"); }
    }
}
