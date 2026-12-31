using System;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private string? waitingDuty;
    private string waitingReason = "";
    private long entryDeadline;
    private uint entryJob, entryActor, entryZone;

    private void DrawRetryPreference(Game game)
    {
        if (!game.CanSetRetrySeed) return;
        var random = game.RerollOnRetry;
        var manual = game.Zone == Scenarios.Umad.UmadZone.Instance &&
            cachedData == PracticeGlass.Options.SoloPicks && cachedPicks?.Mode == Scenarios.Umad.UmadPracticeSelectionMode.Manual;
        if (PracticeGlass.Toggle(manual ? "再练时重抽未指定项" : "再练时重新随机点名", random))
        {
            var seed = random ? game.Opening?.Parameters.Seed ?? game.World.Rng.Seed : 0;
            var run = game.LastRun;
            var opening = game.Opening;
            pending = () =>
            {
                if (Plugin.Multiplayer.InSession || run != game.LastRun || game.Opening != opening || !game.SetRetrySeed(seed))
                    Notice("状态已变化，请重新设置。", true);
                else if (game.Zone == Scenarios.Umad.UmadZone.Instance)
                {
                    PracticeGlass.Options.Reroll = game.RerollOnRetry;
                    Plugin.Config.Save();
                }
            };
        }
        if (!random) ImGui.TextDisabled("保留本轮随机种子，重开时生效。");
    }

    private void RequestEntry(string id)
    {
        if (Plugin.ObjectTable.LocalPlayer is not { } player) return;
        waitingDuty = id;
        entryDeadline = Environment.TickCount64 + 6500;
        entryJob = player.ClassJob.RowId;
        entryActor = player.EntityId;
        entryZone = Plugin.ClientState.TerritoryType;
    }

    internal static string EntryExplanation(string reason) => reason switch
    {
        "not in an inn" => "请先进入旅馆房间。",
        "not logged in" => "等待角色登录完成。",
        "zoning" => "请等场景切换完成。",
        "the previous run" => "上轮练习正在清理。",
        "the zone" => "场景正在载入。",
        _ when reason.StartsWith("casting ") => "施法中，请等待施法结束。",
        _ when reason.StartsWith("entry blocked by client condition") => "角色正在忙碌，请结束当前操作再试。  " + reason.Split(' ')[^1],
        _ => reason
    };

    private void TickEntry()
    {
        if (waitingDuty is not { } id) return;
        if (Plugin.Multiplayer.InSession || plugin.Controls is not { Busy: false, AtPracticeInn: true } ||
            Plugin.ObjectTable.LocalPlayer is not { } player || player.EntityId != entryActor || player.ClassJob.RowId != entryJob ||
            Plugin.ClientState.TerritoryType != entryZone || !IsOpen || page != GlassPage.Home || pending != null ||
            lobbyPage != LobbyPage.Practice || id != lobbyDutyId)
        {
            waitingDuty = null;
            Notice("入场条件已变化，已取消等待。");
            return;
        }
        var reason = Natives.Zone.StartBlockedReason(out var settling);
        waitingReason = EntryExplanation(settling ?? reason ?? "");
        if (reason != null && settling != null && Environment.TickCount64 < entryDeadline) return;
        waitingDuty = null;
        if (reason == null) Send(EnterDuty(id));
        else Notice((settling != null ? "等待超时，请稍后重试。 " : "") + waitingReason, true);
    }
}
