using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private bool picksExpanded;
    private int picksSeat = -1;
    private string? picksError, cachedData;
    private UmadAssignments? cachedPicks;
    private static readonly string[] PickModes = ["纯随机", "智能轮换", "手动指定"];

    private void DrawPicks(int stage, MultiplayerManager? room = null)
    {
        var data = room == null ? Options.SoloPicks : room.Session.UmadPicks;
        if (cachedPicks == null || data != cachedData)
        {
            cachedData = data;
            cachedPicks = UmadAssignments.Read(data);
            picksError = null;
        }
        var current = cachedPicks;
        var editable = room == null || room.CanEditPicks;
        var mode = current.Mode;
        var label = PickModes[(int)mode];
        var bonus = room == null ? Plugin.Config.UmadDamage : room.Session.AiBonuses?.damagePercent;
        var healing = room == null ? Plugin.Config.UmadHealing : room.Session.AiBonuses?.healingPercent;
        var reduction = room == null ? Plugin.Config.UmadReduction : room.Session.AiBonuses?.umadReductionPercent ?? 0;
        if (ImGui.Button($"点名 · {label}   输出 +{bonus}%   治疗 +{healing}%   减伤 {reduction}%   {(picksExpanded ? "收起" : "展开")}###picks", new Vector2(Width, 0)))
        {
            picksExpanded = !picksExpanded;
            picksError = null;
        }
        if (!picksExpanded) return;
        var tankReduction = room == null ? Plugin.Config.UmadAiTankReduction : room.Session.AiBonuses?.umadAiTankReductionPercent ?? 0;
        if (tankReduction > 0) ImGui.TextDisabled($"AI 双 T 额外减伤 {tankReduction}%");

        void Change(Action<UmadAssignments> edit)
        {
            var changed = UmadAssignments.Read(data);
            edit(changed);
            picksError = changed.Conflict();
            if (picksError != null) return;
            if (room != null)
            {
                if (!room.UpdatePicks(changed)) picksError = "房间状态已变化，请等队伍就位后再设置。";
            }
            else
            {
                Options.SoloPicks = changed.Encode();
                Plugin.Config.Save();
            }
        }

        if (room != null) ImGui.TextWrapped(room.IsHost ? "按席位保存，换人仍按该席位分配。修改后全队需重新准备。" : "由房主统一设置。可切换席位查看分配。");
        ImGui.BeginDisabled(!editable);
        var size = (Width - 2 * ImGui.GetStyle().ItemSpacing.X) / 3;
        for (var i = 0; i < PickModes.Length; ++i)
        {
            if (i != 0) ImGui.SameLine();
            if (Choice(PickModes[i], i == (int)mode, size) && i != (int)mode)
                Change(p => p.Mode = (UmadPracticeSelectionMode)i);
        }
        ImGui.EndDisabled();
        if (mode != UmadPracticeSelectionMode.Manual)
        {
            ImGui.TextWrapped(mode == UmadPracticeSelectionMode.Random ? "重新抽取时不参考之前的练习记录。" :
                room == null ? "优先练习你较少遇到的机制分支。" : "按房主的练习记录轮换机制。");
            return;
        }

        var role = PartyRole.ShieldHealer;
        if (room != null)
        {
            if (picksSeat is < 0 or > 7) picksSeat = (int)(room.MyClaimedRole ?? PartyRole.MainTank);
            string Seat(int i) => RoomSeats[i] + "  ·  " + (room.Session.ClaimedBy.TryGetValue((PartyRole)i, out var peer)
                ? room.Session.NameOf(peer) : "AI");
            ImGui.SetNextItemWidth(Width);
            if (ImGui.BeginCombo("##picks-seat", Seat(picksSeat)))
            {
                for (int i = 0; i < 8; ++i)
                    if (ImGui.Selectable(Seat(i) + "###target" + i, i == picksSeat))
                    { picksSeat = i; picksError = null; }
                ImGui.EndCombo();
            }
            role = (PartyRole)picksSeat;
        }
        ImGui.TextDisabled($"P{stage}   未指定项按机制规则随机补齐");
        ImGui.BeginDisabled(!editable);
        if (ImGui.BeginChild("##assignment-list", new Vector2(Width, 10.5f * Em), false))
        {
            foreach (var field in UmadAssignments.Fields)
            {
                if (field.Stage != stage) continue;
                var key = field.Key;
                var tank = room != null ? role.IsTank() : practiceSeat is 0 or 1 ||
                    practiceSeat < 0 && Plugin.Game.World.Party.PlayerRole.IsTank();
                if (key == UmadPick.Holy && tank) continue;
                var selected = current.Get(key, role);
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted(field.Label + (field.Global ? " · 全队" : ""));
                ImGui.SameLine(Width * .54f);
                ImGui.SetNextItemWidth(-1);
                if (!ImGui.BeginCombo("##pick" + key, selected == 0 ? "随机" : field.Choices[selected - 1])) continue;
                for (int i = 0; i <= field.Choices.Length; ++i)
                    if (ImGui.Selectable(i == 0 ? "随机" : field.Choices[i - 1], selected == i))
                        Change(p => p.Set(key, role, i));
                ImGui.EndCombo();
            }
        }
        ImGui.EndChild();
        if (ImGui.SmallButton($"重置 P{stage} 全部点名")) Change(p => p.Reset(stage));
        ImGui.EndDisabled();
        if (picksError != null) ImGui.TextWrapped(picksError);
    }
}
