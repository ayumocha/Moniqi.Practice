using System;
using System.Linq;
using System.Collections.Generic;
using AnoMech.Band;

namespace AnoMech.Multiplayer;

internal sealed record BandResultMessage(RoundResult Result) : MpMessage, IHostOnlyMessage;
internal sealed record PracticeReadyMessage(Guid PeerId, Guid Pull, Guid Revision, bool Ready, bool Reviewing) : MpMessage, IPeerMessage;

internal sealed class ReadyCheck
{
    internal Guid Revision { get; private set; }
    internal readonly HashSet<Guid> Ready = [];
    internal readonly HashSet<Guid> Reviewing = [];
    private string? context;
    internal void Refresh(string key)
    {
        if (context == key) return;
        context = key;
        Revision = Guid.NewGuid();
        Ready.Clear();
        Reviewing.Clear();
    }
    internal bool Update(PracticeReadyMessage vote, Guid pull, IEnumerable<Guid> seated)
    {
        if (pull == Guid.Empty || vote.Pull != pull || vote.Revision != Revision || Revision == Guid.Empty ||
            !seated.Contains(vote.PeerId)) return false;
        var changed = vote.Ready ? Ready.Add(vote.PeerId) : Ready.Remove(vote.PeerId);
        return (vote.Reviewing && !vote.Ready ? Reviewing.Add(vote.PeerId) : Reviewing.Remove(vote.PeerId)) || changed;
    }
    internal void Mirror(LobbyStateMessage lobby)
    {
        Revision = lobby.ReadyRevision;
        Ready.Clear();
        Reviewing.Clear();
        if (lobby.PracticeReady is { Length: <= 8 } ready) Ready.UnionWith(ready);
        if (lobby.Reviewing is { Length: <= 8 } review) Reviewing.UnionWith(review);
    }
}

public sealed partial class MultiplayerManager
{
    internal ReadyCheck Check { get; private set; } = new();
    internal bool PracticeChecks { get; private set; }
    internal bool AllConfirmed => !PracticeChecks || Session.ClaimedBy.Count > 0 &&
        Session.ClaimedBy.Values.All(Check.Ready.Contains);
    internal bool Missing(Guid peer) => peer != MyPeerId && IsPeerStale(peer);
    private bool WaitingForSeat(Guid peer) => peer != MyPeerId &&
        (IsPeerStale(peer) || IsHost && relay is LanRoomConnection lan && !lan.HasLink(peer));

    internal string? RecoveryNotice
    {
        get
        {
            if (!IsLan || !running) return null;
            if (!IsHost && disconnectedSinceMs != null) return "与房主的连接中断，正在自动重连，请保持联机网络开启。";
            if (!Session.ClaimedBy.Values.Any(WaitingForSeat))
                return Plugin.Game.RoomClockHeld ? "正在恢复队员状态，本轮已暂停，恢复后自动继续。" : null;
            return Plugin.Game.RoomClockHeld
                ? "队员掉线，本轮已暂停。重连后自动继续，超时则留在场内重新准备。"
                : "队员连接中断，正在保留站位。重连超时后可在场内重新准备。";
        }
    }
    internal bool UmadSelected => ProjectRoomDuty.FromWire(Session.ScenarioIndex)?.Id.StartsWith("umad.") == true;
    internal bool CanEditPicks => IsHost && IsConnected && !IsReconnecting && UmadSelected &&
        !IsStartCheckPending && Plugin.Game.ActiveScenario == null && Plugin.Game.Opening?.Requested != true &&
        !Plugin.Game.CountingDown && (!running || PracticeChecks && !hostScenarioStarted);
    internal bool UpdatePicks(Scenarios.Umad.UmadAssignments plan)
    {
        if (!CanEditPicks || plan.Conflict() != null) return false;
        var data = plan.Encode();
        if (Session.UmadPicks == data) return true;
        var ui = Plugin.Config.PracticeUi ??= new();
        ui.HostPicks = data;
        Plugin.Config.Save();
        Session.UmadPicks = data;
        BroadcastLobbyState();
        return true;
    }

    internal void EnablePracticeFlow() => PracticeChecks = true;
    private void RefreshCheck()
    {
        if (!IsHost || !PracticeChecks) return;
        var seats = Session.ClaimedBy.OrderBy(s => s.Key).Select(s =>
            $"{s.Key}:{s.Value}:{Session.Jobs.GetValueOrDefault(s.Value)}:{Session.DebugBots.Contains(s.Value)}:{Session.ProtectedPlayers.Contains(s.Value)}");
        var ai = Session.AiBonuses;
        Check.Refresh($"{Session.PullId}/{Session.Invincible}/{Session.UmadPicks}/" +
            $"{ai?.damagePercent}/{ai?.healingPercent}/{ai?.healingPriority}/{ai?.umadReductionPercent}/{ai?.umadAiTankReductionPercent ?? 0}/{ai?.autoStop}/{string.Join("/", seats)}");
    }
    private Guid ReadyRevision()
    {
        RefreshCheck();
        return Check.Revision;
    }
    internal void ConfirmReady(bool ready, bool reviewing = false)
    {
        if (!PracticeChecks || !IsConnected || !running || MyClaimedRole == null ||
            Plugin.Game.ActiveScenario != null || Plugin.Game.Opening?.Requested == true) return;
        var message = new PracticeReadyMessage(MyPeerId, Session.PullId, Check.Revision, ready, reviewing);
        if (IsHost) ReceiveReady(message);
        else _ = Send(message);
    }
    private void ReceiveReady(PracticeReadyMessage vote)
    {
        if (!PracticeChecks || !running || hostScenarioStarted || Plugin.Game.Opening?.Requested == true) return;
        RefreshCheck();
        if (Check.Update(vote, Session.PullId, Session.ClaimedBy.Values)) BroadcastLobbyState();
    }
    private Guid requester, requestPull;
    private long requestExpires, nextRequest;
    internal Guid? Requester => IsHost && requestPull == Session.PullId && Environment.TickCount64 < requestExpires &&
        Session.RoleOf(requester) != null && CanReturnToOpening ? requester : null;
    private void SuggestRestart(Guid peer)
    {
        var now = Environment.TickCount64;
        if (!CanReturnToOpening || requestPull == Session.PullId && now < nextRequest) return;
        requestPull = Session.PullId;
        requester = peer;
        requestExpires = now + 12000;
        nextRequest = requestExpires + 3000;
    }
    internal void DecideRestart(Guid pull, Guid peer, bool approve)
    {
        if (pull != Session.PullId || Requester != peer) return;
        requestExpires = 0;
        if (approve) ReturnToRoomOpening();
    }
    internal void SendResult(RoundResult result)
    {
        if (InSession && IsHost && Session.PullId == result.Id && result.Valid)
            _ = Send(new BandResultMessage(result));
    }
}
