using System;
using System.Linq;
using System.Collections.Generic;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.ActionLab;
using Dalamud.Bindings.ImGui;
using Moniqi.Control.Protocol;
using Starlit.Hall;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private enum LobbyPage { Practice, Hall, Rooms }
    private LobbyPage lobbyPage;
    private string lobbyDutyId = "", roomAlias = "", roomInvite = "", roomAddress = "";
    private bool aliasLoaded, creatingRoom;
    private string[]? addresses;
    private static string[] LocalNetworks()
    {
        try
        {
            return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Select(u => u.Address.ToString()).Distinct().ToArray();
        }
        catch (System.Net.NetworkInformation.NetworkInformationException) { return []; }
    }
    private bool showRoomGuide, validRoomKey;
    private static readonly string[] RoomSeats = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    internal void OpenRooms()
    {
        page = GlassPage.Home;
        lobbyPage = LobbyPage.Rooms;
        IsOpen = true;
        BringToFront();
    }

    internal void ClearOnLogout()
    {
        pending = null;
        notice = confirm = null;
        lobbyDutyId = "";
        loadedPrefs = false;
        page = GlassPage.Home;
        ResetLobby();
    }

    private void ResetLobby()
    {
        lobbyPage = LobbyPage.Practice;
        roomInvite = "";
        validRoomKey = false;
        roomAddress = "";
        showRoomGuide = false;
        aliasLoaded = false;
        if (confirm == "leaveRoom") confirm = null;
    }

    private void DrawLobby(GameRuntimeControlAdapter controls, MultiplayerManager mp, bool busy)
    {
        if (mp.InSession)
        {
            // A room opened on the desktop owns the same panel, including while connecting.
            lobbyPage = LobbyPage.Rooms;
            roomInvite = "";
            validRoomKey = false;
            aliasLoaded = false;
            DrawRoom(controls, mp, busy);
            return;
        }

        var atInn = controls.AtPracticeInn;
        if (lobbyPage != LobbyPage.Practice)
        {
            ImGui.TextColored(Gold, lobbyPage == LobbyPage.Hall ? "游戏大厅" : "联机房间");
            if (HeaderButton("返回")) ResetLobby();
            ImGui.Separator();
        }
        if (!atInn) ImGui.TextDisabled("请进入旅馆房间，等待场地就绪。");
        ImGui.BeginDisabled(busy);
        switch (lobbyPage)
        {
            case LobbyPage.Practice:
                DrawDutyPicker(controls, atInn, busy);
                break;
            case LobbyPage.Hall:
                if (HallFeatures.ActionLabEnabled && Button("lab", PracticeIcon.Duty, "进入动作练习场", Width,
                    "使用当前 100 级战斗职业，入场后选择练招、对练或肉鸽冒险。", !atInn, Primary))
                    Send("enter", dutyId: ActionLabDuty.Id);
                if (plugin.Cards is { } cards && Button("ddz", PracticeIcon.Party, "斗地主 · 单人开桌", Width,
                    "与两名电脑牌友对局。联机开桌请使用桌面游戏大厅。", !atInn || !controls.CanVisitCardRoom))
                    cards.Enqueue("");
                if (plugin.Cards == null && !HallFeatures.ActionLabEnabled)
                    ImGui.TextWrapped("请使用橙月登录后进入斗地主牌室。");
                break;
            case LobbyPage.Rooms:
                DrawRoomSetup(controls, mp);
                break;
        }
        ImGui.EndDisabled();
    }

    private void DrawRoomSetup(GameRuntimeControlAdapter controls, MultiplayerManager mp)
    {
        if (!aliasLoaded)
        {
            aliasLoaded = true;
            roomAlias = Plugin.Config.SavedRoomAlias ?? "";
        }
        ImGui.SetNextItemWidth(Width);
        ImGui.InputTextWithHint("##room-alias", "联机昵称（留空随机）", ref roomAlias, 128);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("使用后记住昵称。清空可重新随机生成。昵称对队友可见。");
        var alias = roomAlias.Trim();
        var validName = alias.Length == 0 || PracticePresentation.IsValidAlias(alias);
        var disabled = !controls.CanManageRooms || !validName;
        var button = Width * .37f;
        var input = Width - button - ImGui.GetStyle().ItemSpacing.X;
        var side = Half;
        if (PracticeGlass.Choice("加入朋友", !creatingRoom, side)) creatingRoom = false;
        ImGui.SameLine();
        if (PracticeGlass.Choice("我要建房", creatingRoom, Width)) creatingRoom = true;
        if (creatingRoom)
        {
        addresses ??= LocalNetworks();
        ImGui.SetNextItemWidth(input);
        if (ImGui.BeginCombo("##net", "选取本机 IPv4"))
        {
            foreach (var ip in addresses) if (ImGui.Selectable(ip + (ip == "127.0.0.1" ? "  ·  仅同机" : ""))) roomAddress = ip;
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        if (ImGui.Button("刷新网络")) addresses = null;
        ImGui.SetNextItemWidth(input);
        ImGui.InputTextWithHint("##room-address", "房主虚拟 IP", ref roomAddress, 64);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("从 UU 的「复制 IP 地址」或 Radmin 窗口复制。同机双开请填 127.0.0.1。");
        ImGui.SameLine();
        if (Button("room-create", PracticeIcon.Party, "创建房间", button, "创建后复制小队密钥，私发给队员。", disabled || string.IsNullOrWhiteSpace(roomAddress)))
            Send(new ControlCommand { action = "createRoom", playerAlias = alias,
                roomOptions = new() { address = RoomOptions.LanPrefix + roomAddress.Trim() } });
        }
        else
        {
        ImGui.SetNextItemWidth(input);
        if (ImGui.InputTextWithHint("##room-invite", "队员粘贴小队密钥", ref roomInvite, 256, ImGuiInputTextFlags.Password))
            validRoomKey = LanInvite.TryParse(roomInvite, out _);
        ImGui.SameLine();
        if (Button("room-join", PracticeIcon.Ready, "加入房间", button, "粘贴房主发来的小队密钥后加入。",
            disabled || !validRoomKey, Primary))
            Send(new ControlCommand { action = "joinRoom", playerAlias = alias, roomOptions = new() { invite = roomInvite.Trim() } });
        }
        if (!validName) ImGui.TextWrapped("昵称限 31 个 UTF-8 字节，可用汉字、字母、数字、空格和间隔符。");
        else if (!creatingRoom && !validRoomKey && !string.IsNullOrWhiteSpace(roomInvite)) ImGui.TextWrapped(RoomGuide.KeyHint);
        else ImGui.TextWrapped("同机双开房主填 127.0.0.1。异地先加入同一 UU 房间或 Radmin 网络。");
        if (GameRuntimeControlAdapter.RoomDetail(mp) is { Length: > 0 } detail) ImGui.TextWrapped(detail);
        DrawRoomGuide(ref showRoomGuide);
    }

    internal static void DrawRoomGuide(ref bool expanded)
    {
        ImGui.Checkbox("联机说明", ref expanded);
        if (!expanded) return;
        if (ImGui.BeginChild("##room-guide", new(0, ImGui.GetTextLineHeightWithSpacing() * 10), true))
        {
            ImGui.TextWrapped(RoomGuide.Local);
            ImGui.TextWrapped(RoomGuide.DifferentIp);
            ImGui.TextColored(Gold, "方式一 · 网易 UU 云联机");
            ImGui.TextWrapped(RoomGuide.UuHost);
            ImGui.TextWrapped(RoomGuide.UuGuest);
            ImGui.TextWrapped(RoomGuide.UuAddress);
            ImGui.TextColored(Gold, "方式二 · Radmin");
            ImGui.TextWrapped(RoomGuide.Radmin);
            ImGui.TextColored(Gold, "回到模拟器");
            ImGui.TextWrapped(RoomGuide.Practice);
        }
        ImGui.EndChild();
    }

    private static bool RoomConnecting(MultiplayerManager mp) =>
        mp.IsHostConnecting || mp.PreparingRoomMapping || !mp.IsHost && !mp.EverHeardFromHost;

    private void DrawRoom(GameRuntimeControlAdapter controls, MultiplayerManager mp, bool busy)
    {
        var connecting = RoomConnecting(mp);
        var connected = !connecting && mp.IsConnected && !mp.IsReconnecting;
        var state = mp.IsReconnecting ? "正在重连…" : connecting ? mp.IsHost ? "正在创建房间…" : "正在加入房间…" :
            !mp.IsConnected ? "房间已断开" : mp.IsRunning ? Plugin.Game.ActiveScenario != null ? "联机练习中" :
            Plugin.Game.Opening?.Ready == true ? "队伍已就位" : "正在入场…" : mp.LobbyLocked ? "正在检查全队…" : "联机房间";
        ImGui.TextColored(Gold, state);
        if (connected && !mp.LobbyLocked)
        {
            ImGui.SameLine();
            ImGui.TextColored(Quiet, $"·  {(mp.IsHost ? "房主" : "队员")}  ·  {mp.Session.ClaimedBy.Count}/{mp.Session.Names.Count} 人已就座");
            if (ImGui.IsItemHovered()) ImGui.SetTooltip($"我的联机昵称  ·  {mp.OwnRoomName}\n未占用的站位由 AI 补齐。");
        }
        ImGui.Separator();
        ImGui.BeginDisabled(busy || !controls.CanManageRooms);
        if (confirm == "leaveRoom") ConfirmAction(true, mp.IsHost);
        else
        {
            if (connected && !mp.LobbyLocked)
            {
                ImGui.BeginDisabled(!controls.RoomLobbyReady(mp));
                DrawRoomSelection(mp);
                ImGui.EndDisabled();
            }
            if (GameRuntimeControlAdapter.RoomDetail(mp) is { Length: > 0 } detail) ImGui.TextWrapped(detail);
            if (mp.IsHost && mp.RoomMappingDetail is { Length: > 0 } address) ImGui.TextWrapped(address);
            var half = Half;
            if (connected && mp.IsHost && mp.FullInvite is { Length: > 0 } invite)
            {
                if (Button("room-copy", PracticeIcon.Party, "复制小队密钥", half, "密钥仅私发给可信队友。"))
                {
                    ImGui.SetClipboardText(invite);
                    Notice("已复制小队密钥，请仅私发给队友。");
                }
                ImGui.SameLine();
            }
            var label = connecting ? "取消连接" : mp.IsHost ? "解散房间" : "离开房间";
            if (Button("room-leave", PracticeIcon.Leave, label, Width, connecting ? "取消本次连接。" : "点击后需要再次确认。"))
            {
                if (connecting) Send("leaveRoom");
                else confirm = "leaveRoom";
            }
        }
        ImGui.EndDisabled();
        if (!mp.LobbyLocked && confirm == null) DrawRoomGuide(ref showRoomGuide);
    }

    private static string RoomTitle(ProjectRoomDuty duty)
    {
        // Keep the phase visible in the narrow preview. The tooltip carries the full catalog title.
        var level = duty.Title.IndexOf(" (Lv.", StringComparison.Ordinal);
        return (level < 0 ? duty.Title : duty.Title[..level]).Replace("绝境战", "");
    }

    internal static string RoomEntry(int stage, int scope, int slice) =>
        scope == 0 ? stage == 1 ? "umad.full" : $"umad.p{stage}" :
            $"umad.practice.{stage}.{(scope == 1 ? 0 : slice)}";

    internal static (int Stage, int Scope, int Slice) RoomRange(string entry)
    {
        var fields = entry.Split('.');
        if (fields.Length == 4 && int.TryParse(fields[2], out var p) && int.TryParse(fields[3], out var drill))
            return (p, drill == 0 ? 1 : 2, drill);
        return (entry.StartsWith("umad.p") && int.TryParse(entry[6..], out var stage) ? stage : 1, 0, 0);
    }

    private void DrawRoomDrills(ProjectRoomDuty selected)
    {
        var (stage, scope, slice) = RoomRange(selected.Id);
        if (PracticeGlass.Options.LastRoomEntry is { } previous && previous != selected.Id &&
            ProjectRoomDuty.ListedDuties.FirstOrDefault(d => d.Id == previous && d.Id.StartsWith("umad.")) is { } last &&
            ImGui.SmallButton("上次练习  ·  " + RoomTitle(last)))
            (stage, scope, slice) = RoomRange(previous);
        var size = (Width - 4 * ImGui.GetStyle().ItemSpacing.X) / 5;
        for (int i = 1; i <= 5; i++)
        {
            if (i > 1) ImGui.SameLine();
            if (PracticeGlass.Choice($"P{i}", stage == i, size) && stage != i)
            { stage = i; slice = scope == 2 ? 1 : 0; }
        }
        var list = Scenarios.Umad.UmadPracticeDirector.GetSlicesForStage(stage);
        if (scope == 2 && list.Count <= 1) scope = 1;
        scope = RangeButtons(scope, list.Count > 1);
        if (scope == 2)
        {
            slice = Math.Clamp(slice, 1, list.Count - 1);
            ImGui.SetNextItemWidth(Width);
            if (ImGui.BeginCombo("##roomDrill", list[slice].ShortLabel))
            {
                foreach (var spec in list.Skip(1))
                    if (ImGui.Selectable(spec.ShortLabel, slice == spec.SliceIndex)) slice = spec.SliceIndex;
                ImGui.EndCombo();
            }
            ImGui.TextWrapped(list[slice].Hint + "  本段到点结算。");
        }
        else ImGui.TextWrapped(scope == 0 ? $"P{stage} 开场 → P5 结束" : $"P{stage} 开场 → 本阶段结束");
        var id = RoomEntry(stage, scope, slice);
        if (id != selected.Id && ProjectRoomDuty.ListedDuties.Any(d => d.Id == id))
        {
            PracticeGlass.Options.LastRoomEntry = id;
            Plugin.Config.Save();
            Send(new ControlCommand { action = "roomSelect", roomOptions = new() { scenario = id } });
        }
    }

    private void DrawRoomSelection(MultiplayerManager mp)
    {
        var selected = ProjectRoomDuty.FromWire(mp.Session.ScenarioIndex);
        if (mp.IsHost)
        {
            static string Group(ProjectRoomDuty duty) => duty.Id.Split('.')[0] switch
            {
                "dragonsong" => "龙诗绝境战", "fru" => "伊甸绝境战", "umad" => "绝妖星乱舞", "top" => "欧米茄绝境验证战",
                "tea" => "绝亚历山大", "training" => "木人练习场", _ => duty.Title
            };
            var group = selected == null ? null : Group(selected);
            ImGui.SetNextItemWidth(Width);
            if (ImGui.BeginCombo("##room-instance", group ?? "选择副本…"))
            {
                foreach (var choices in ProjectRoomDuty.ListedDuties.GroupBy(Group))
                {
                    if (ImGui.Selectable(choices.Key, choices.Key == group) && choices.Key != group)
                        Send(new ControlCommand { action = "roomSelect", roomOptions = new() { scenario = choices.First().Id } });
                    if (choices.Key == group) ImGui.SetItemDefaultFocus();
                }
                ImGui.EndCombo();
            }
            if (Plugin.Game.ZoneReady && Plugin.Game.Mode == SessionMode.Host && selected?.Id.StartsWith("umad.") == true)
                DrawRoomDrills(selected);
            else if (Plugin.Game.ZoneReady && Plugin.Game.Mode == SessionMode.Host)
            {
                ImGui.SetNextItemWidth(Width);
                if (ImGui.BeginCombo("##room-duty", selected == null ? "选择副本和起点…" : RoomTitle(selected)))
                {
                    foreach (var option in ProjectRoomDuty.ListedDuties.Where(d => Group(d) == group))
                    {
                        if (ImGui.Selectable(RoomTitle(option) + "###" + option.Id, option == selected) && option != selected)
                            Send(new ControlCommand { action = "roomSelect", roomOptions = new() { scenario = option.Id } });
                        if (ImGui.IsItemHovered()) ImGui.SetTooltip(option.Title);
                        if (option == selected) ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(selected?.Title ?? "选择后自动同步给全队。");
            }
        }
        else ImGui.TextWrapped(selected?.Title ?? "等待房主选择副本。");
        if (selected?.Id.Split('.')[0] == "umad")
        {
            DrawUmadCredit();
            if (!Plugin.Game.ZoneReady) ImGui.TextDisabled("入场后由房主选择阶段与机制，空位由 AI 补齐。");
            else DrawPicks(RoomRange(selected.Id).Stage, mp);
        }

        if (mp.MyClaimedRole.HasValue && plugin.Controls is { } controls)
            DrawPlayerControls(Plugin.Game, controls, false);
        if (ImGui.CollapsingHeader($"队伍站位 · {mp.Session.ClaimedBy.Count} 人 / {8 - mp.Session.ClaimedBy.Count} AI", ImGuiTreeNodeFlags.DefaultOpen))
        {
            for (int i = 0; i < 8; i++)
            {
                var claimed = mp.Session.ClaimedBy.TryGetValue((PartyRole)i, out var member);
                ImGui.TextColored(claimed ? PracticeGlass.Ice : Quiet, RoomSeats[i]);
                ImGui.SameLine(4 * Em);
                var job = mp.Session.Jobs.GetValueOrDefault(member);
                var jobName = job > 0 && job < Band.Plan.Jobs.Length ? Band.Plan.Jobs[job] : "";
                ImGui.TextWrapped(claimed ? $"{mp.Session.NameOf(member)} {(member == mp.MyPeerId ? "· 我" : member == mp.Session.HostId ? "· 房主" : "")}  {jobName}  " +
                    (mp.Session.DebugBots.Contains(member) ? "托管" : "手操") + (mp.Session.Protects((PartyRole)i) ? " · 无敌" : "") : "AI 补位");
            }
        }
        var seat = mp.MyClaimedRole;
        ImGui.SetNextItemWidth(Width);
        if (ImGui.BeginCombo("##room-seat", seat.HasValue ? "我的站位  ·  " + RoomSeats[(int)seat.Value] : "选择我的站位…"))
        {
            for (var i = 0; i < RoomSeats.Length; i++)
            {
                var mine = seat == (PartyRole)i;
                var taken = !mine && mp.Session.ClaimedBy.ContainsKey((PartyRole)i);
                ImGui.BeginDisabled(taken);
                if (ImGui.Selectable(RoomSeats[i] + (taken ? "  ·  已占用" : ""), mine) && !mine && !taken)
                    Send(new ControlCommand { action = "roomSeat", role = i });
                ImGui.EndDisabled();
                if (mine) ImGui.SetItemDefaultFocus();
            }
            if (seat.HasValue && ImGui.Selectable("释放站位")) Send(new ControlCommand { action = "roomSeat", role = -1 });
            ImGui.EndCombo();
        }
        if (mp.IsHost)
        {
            var waiting = mp.Session.ClaimedBy.Count < mp.Session.Names.Count;
            var arranging = Plugin.Game.ZoneReady && Plugin.Game.Mode == SessionMode.Host;
            if (Button("room-start", PracticeIcon.Ready, waiting ? "等待全员就座" : arranging ? "全队就位" : "全队入场", Width,
                arranging ? "应用当前职业、站位和起点，重新准备。空位由 AI 补齐。" : "房间内所有玩家选好站位后，由房主带队入场。空位由 AI 补齐。",
                waiting || !seat.HasValue || selected?.Listed != true, Primary))
                Send(new ControlCommand { action = "roomStart", roomOptions = new() { scenario = selected!.Id } });
        }
        else if (seat.HasValue) ImGui.TextDisabled("已就座，等待房主带队入场。");
    }
}
