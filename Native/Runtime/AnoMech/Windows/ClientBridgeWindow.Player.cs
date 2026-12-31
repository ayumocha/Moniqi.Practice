using static AnoMech.Windows.PracticeGlass;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Multiplayer;
using Dalamud.Bindings.ImGui;
using Moniqi.Control.Protocol;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private void DrawPlayerControls(Game game, GameRuntimeControlAdapter controls, bool more)
    {
        var mp = Plugin.Multiplayer;
        var room = mp.InSession;
        var ai = room ? mp.DebugBotControlled : controls.LocalAi;
        var can = room ? mp.OwnAiConfirmed && (mp.CanChangeLiveSeatAi ||
            controls.RoomLobbyReady(mp) && mp.MyClaimedRole.HasValue && MultiplayerManager.SupportsSeatAi(mp.TryResolveScenario()))
            : ai || controls.CanEnableLocalAi;
        var god = room ? mp.MySeatProtected : game.GodMode;
        var scope = room ? mp.IsHost ? "自己和 AI" : "自己" : "自己和 AI";
        ImGui.PushID("player-controls");
        ImGui.BeginDisabled(controls.Busy || pending != null);
        if (Button("seat", PracticeIcon.Assist, ai ? "本人 · AI 托管" : "本人 · 手操", (Width - Gap) / 2,
                ai ? "关闭后立即恢复自己操作。" : can ? "仅托管自己的站位。" :
                room ? "请先选好站位，等待房间同步。" : "请在副本准备就绪后、开战前开启。", !can, ai ? Enabled : Base))
            Send("setPlayerAi", !ai);
        ImGui.SameLine(0, Gap);
        if (Button("protection", PracticeIcon.Invincible, scope + (god ? " · 无敌开" : " · 无敌关"), Width,
                scope + "受到保护，仍记录失误。", room && !mp.CanProtectMySeat, god ? Enabled : Base))
            Send("setInvincible", !god);
        if (more)
        {
            if (!room) DrawPracticeSpeed(game);
            if (!room || mp.CanSetRoomAiBonuses)
            {
                var mobile = room ? mp.Session.MobileCast ?? Plugin.Config.CasterAiMobileCast : Plugin.Config.CasterAiMobileCast;
                if (PracticeGlass.Toggle("法系和治疗 AI 移动施法", mobile)) Send("setCasterMobileCast", !mobile);
            }
            else ImGui.TextDisabled("移动施法由房主设置，联机固定原速。");
        }
        ImGui.EndDisabled();
        ImGui.PopID();
    }

    private void DrawPracticeSpeed(Game game)
    {
        ImGui.SetNextItemWidth(Width * .48f);
        if (!ImGui.BeginCombo("机制速度", $"{game.EventTimeScale:0.##} ×")) return;
        foreach (var rate in new[] { .5f, .75f, 1f, 1.25f, 1.5f, 2f })
            if (ImGui.Selectable($"{rate:0.##} ×", game.EventTimeScale == rate))
                Send(new ControlCommand { action = "setSpeed", speed = rate });
        ImGui.EndCombo();
    }
}
