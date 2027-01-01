using System;
using System.Numerics;
using AnoMech.Control;
using AnoMech.Core.Game;
using AnoMech.Scenarios.ActionLab;
using AnoMech.Scenarios.Dragonsong;
using AnoMech.Scenarios.Training;
using AnoMech.Scenarios.Umad;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Moniqi.Control.Protocol;
using static AnoMech.Windows.PracticeGlass;
using Coach = AnoMech.Windows.MechanicTeachingOverlay;

namespace AnoMech.Windows;

internal enum GlassPage { Home, Tools, Coach, Guide, Settings }

public sealed partial class ClientBridgeWindow
{
    private const ImGuiWindowFlags GlassFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse |
        ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoResize;
    private GlassPage page, beforeSettings, beforeGuide;
    private bool frozen, live, foldedPreparation;
    private object? glassZone;
    private int settingsSection;
    private int practiceStage, practiceMode, practiceSeat;
    private bool practiceFreeze, onlyStage;
    private bool loadedPrefs, draftBound, showPracticeTools, changingArena;
    private PracticeOpening? draftOpening;
    private readonly int[] practiceSlices = new int[5];
    private int PracticeSlice
    {
        get => practiceSlices[practiceStage - 1];
        set => practiceSlices[practiceStage - 1] = UmadPracticeDirector.GetSliceSpec(practiceStage, value).SliceIndex;
    }
    private int guideStage;
    private GlassPage? sizedPage;
    private Vector2 guideSize, coachSize;


    internal void OpenSettings()
    {
        if (page != GlassPage.Settings) beforeSettings = page;
        page = GlassPage.Settings;
        IsOpen = true;
        BringToFront();
    }

    internal static float WindowWidth(GlassPage page, bool combat, bool small, float unit, float screen)
    {
        float units = page switch
        {
            GlassPage.Settings => 36,
            GlassPage.Guide => 43,
            GlassPage.Coach => 31,
            GlassPage.Tools => 25,
            _ when combat => 21,
            _ => small ? 24 : 32
        };
        return MathF.Min(units * unit, MathF.Max(1, screen - 8));
    }

    private bool CanFoldPreparation(Game? game)
    {
        if (game == null || page != GlassPage.Home || game.Zone != UmadZone.Instance || !game.ZoneReady ||
            commandLeave || confirm != null || changingArena || pending != null || game.ActiveScenario != null ||
            game.CountingDown || game.Opening?.Requested == true || PullCountdown.Remaining(game) is > 0) return false;
        var room = Plugin.Multiplayer;
        if (room?.InSession == true) return room.PracticeChecks && room.IsConnected && room.RecoveryNotice == null &&
            Multiplayer.ProjectRoomDuty.FromWire(room.Session.ScenarioIndex)?.Id.StartsWith("umad.") == true;
        return CanChooseDrill(game, false) && game.Opening?.Parameters.Scenario is UmadRun;
    }

    internal static string PreparationLabel(int stage, int seat, bool room, bool ready)
        => $"P{stage}   {(room ? ready ? "已准备" : "未准备" : "准备中")}   {(seat is >= 0 and < 8 ? RoomSeats[seat] : "待选位")}";

    private void DrawFoldedPreparation(Game game)
    {
        var room = Plugin.Multiplayer;
        var linked = room.InSession;
        var stage = linked ? RoomRange(Multiplayer.ProjectRoomDuty.FromWire(room.Session.ScenarioIndex)!.Id).Stage : practiceStage;
        var job = Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0;
        var seat = linked ? (int?)room.MyClaimedRole ?? -1 : practiceSeat >= 0 ? practiceSeat :
            practiceSeat == -1 && job is >= 19 and <= 42 ? (int)Core.Game.Party.PartyPresets.SkipRoleForJob((byte)job) :
            (int)game.World.Party.PlayerRole;
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(PreparationLabel(stage, seat, linked, linked && room.Check.Ready.Contains(room.MyPeerId)));
        Right(1.85f * Em);
        if (Icon(FontAwesomeIcon.EllipsisH, "展开准备面板")) foldedPreparation = false;
        DrawNotice();
    }

    private bool CompactRun(Game? game)
    {
        if (commandLeave) return false;
        if (page == GlassPage.Home && game?.ActiveScenario is UmadRun { ClockReady: true } &&
            Plugin.Multiplayer?.InSession == true && !game.Paused && confirm == null && Options.CompactCombat) return true;
        if (page != GlassPage.Home || game?.Mode != SessionMode.Local || confirm != null ||
            game.Zone is null or TrainingZone or ActionLabZone || Plugin.Multiplayer?.InSession != false ||
            game.ActiveScenario is DragonsongRun { ShowingVictory: true } ||
            game.Opening?.Requested == true || PullCountdown.Remaining(game) is > 0) return false;
        if (frozen) return Coach.Snapshot != null;
        return live && Options.CompactCombat && (Coach.Snapshot != null ||
            !game.World.Teaching.Enabled && game.ManualPulls && game.LastRun?.Interactive == true);
    }

    public override void PreDraw()
    {
        var game = Plugin.Game;
        var state = Coach.Snapshot;
        var nextFreeze = state is { IsTeachingPaused: true, Freeze: not null };
        var nextLive = game != null && MechanicTeaching.CanPresent(game) && game.Opening == null;
        if (game?.Zone != glassZone || frozen != nextFreeze || live != nextLive)
        {
            if (game?.Zone != glassZone || nextLive)
            {
                if (game?.Zone != glassZone) nextArena = 0;
                draftBound = false;
                draftOpening = null;
                changingArena = false;
                showPracticeTools = false;
            }
            glassZone = game?.Zone;
            if (page is not (GlassPage.Settings or GlassPage.Guide) || nextFreeze) page = GlassPage.Home;
            else beforeSettings = GlassPage.Home;
            frozen = nextFreeze;
            live = nextLive;
        }
        if (page == GlassPage.Coach && state == null) page = GlassPage.Home;
        if (page == GlassPage.Guide && guideStage == 0 && state?.Overview?.Chapters is not { Count: > 0 })
            page = GlassPage.Home;
        if (!loadedPrefs)
        {
            loadedPrefs = true;
            lobbyDutyId = Options.LastDuty;
        }
        var view = ImGui.GetMainViewport();
        if (foldedPreparation && (!CanFoldPreparation(game) || game?.Opening != draftOpening && !Plugin.Multiplayer.InSession))
            foldedPreparation = false;
        var width = WindowWidth(page, foldedPreparation || CompactRun(game),
            game?.Zone == null && Options.CompactLobby && lobbyPage == LobbyPage.Practice && Plugin.Multiplayer?.InSession != true,
            18 * Scale * Math.Clamp(Options.TextSize, 15, 24) / 18f, view.WorkSize.X);
        if (page == GlassPage.Settings && settingsSection is 3 or 4 or 5 or 6)
            width = Math.Min(48 * Scale * Options.TextSize, view.WorkSize.X * .94f);
        Flags = GlassFlags | (Options.LockPosition ? ImGuiWindowFlags.NoMove : 0);
        if (page is GlassPage.Guide or GlassPage.Coach)
        {
            Flags &= ~(ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoResize);
            var em = Math.Clamp(Options.TextSize, 15, 24) * Scale;
            var max = Vector2.Max(Vector2.One, view.WorkSize * .95f);
            var min = Vector2.Min(new Vector2(page == GlassPage.Guide ? 31 : 26, 18) * em, max);
            if (sizedPage != page)
            {
                var saved = page == GlassPage.Guide ? guideSize : coachSize;
                var desired = saved == default ? new Vector2(width, em * 30.5f) : saved * em;
                ImGui.SetNextWindowSize(Vector2.Clamp(desired, min, max));
            }
            ImGui.SetNextWindowSizeConstraints(min, max);
        }
        else ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0), new Vector2(width, view.WorkSize.Y * .92f));
        sizedPage = page;
        ImGui.SetNextWindowPos(view.WorkPos + new Vector2(24, 30) * Scale, ImGuiCond.FirstUseEver);
        Push();
    }

    public override void PostDraw() => Pop();

    private void Top(string caption, bool back = false, bool book = false, bool mini = false, bool fold = false)
    {
        ImGui.PushID("glass-title");
        if (back)
        {
            if (Icon(FontAwesomeIcon.ArrowLeft, "返回")) GoBack();
        }
        else
        {
            if (Icon(FontAwesomeIcon.Feather, "收起窗口")) IsOpen = false;
        }
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(caption);
        var buttons = (book ? 1 : 0) + (mini || fold ? 1 : 0) + (page != GlassPage.Settings ? 1 : 0) + 1;
        var spacing = ImGui.GetStyle().ItemSpacing;
        spacing.X = MathF.Max(spacing.X, .55f * Em);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, spacing);
        Right(TitleToolsWidth(buttons, Em, spacing.X));
        if (book)
        {
            if (Icon(FontAwesomeIcon.BookOpen, "攻略手册")) OpenGuide();
            ImGui.SameLine();
        }
        if (fold)
        {
            if (Icon(FontAwesomeIcon.Compress, "收起准备面板")) foldedPreparation = true;
            ImGui.SameLine();
        }
        if (mini)
        {
            if (Icon(Options.CompactLobby ? FontAwesomeIcon.Expand : FontAwesomeIcon.Compress, "精简 / 展开"))
            {
                Options.CompactLobby = !Options.CompactLobby;
                Plugin.Config.Save();
            }
            ImGui.SameLine();
        }
        if (page != GlassPage.Settings)
        {
            if (Icon(FontAwesomeIcon.Cog, "设置")) OpenSettings();
            ImGui.SameLine();
        }
        if (Icon(FontAwesomeIcon.Times, back ? "返回" : "关闭窗口"))
        {
            if (back) GoBack();
            else IsOpen = false;
        }
        ImGui.PopStyleVar();
        ImGui.PopID();
    }

    private void GoBack() => page = page switch
    {
        GlassPage.Guide => beforeGuide,
        GlassPage.Settings => beforeSettings,
        _ => GlassPage.Home
    };

    private void OpenGuide()
    {
        beforeGuide = page;
        var selecting = CanChooseDrill(Plugin.Game, Plugin.Multiplayer.InSession) && draftBound;
        guideStage = selecting ? practiceStage : Coach.ResolveUmadStage(Plugin.Game) ?? 0;
        Coach.OpenChapter(guideStage, selecting ? PracticeSlice : null);
        page = GlassPage.Guide;
    }

    private bool DrawGlassPage()
    {
        var game = Plugin.Game;
        var snapshot = Coach.Snapshot;
        if (page == GlassPage.Settings)
        {
            DrawSettingsPage();
            return true;
        }
        if (game == null || plugin.Controls == null || unavailable() != null)
        {
            Top("一休尼乐队小帮手");
            return false;
        }
        var book = game.Zone != null && (snapshot?.Overview?.Chapters is { Count: > 0 } || game.Zone == UmadZone.Instance);
        if (page == GlassPage.Guide)
        {
            guideSize = ImGui.GetWindowSize() / Em;
            Top("攻略手册", true);
            var next = Coach.DrawBook(guideStage, snapshot?.Overview, frozen,
                game.Zone != null && game.Mode == SessionMode.Local && !Plugin.Multiplayer.InSession &&
                game.ZoneReady && game.ActiveScenario == null && pending == null && !plugin.Controls.Busy && game.Opening?.Requested != true);
            if (next >= 0)
            {
                if (CanChooseDrill(game, Plugin.Multiplayer.InSession))
                {
                    practiceStage = guideStage;
                    PracticeSlice = next;
                }
                else Coach.PracticeChapter(game, guideStage, next);
                page = GlassPage.Home;
            }
            else if (next == -2) GoBack();
            return true;
        }
        if (page == GlassPage.Coach && snapshot != null)
        {
            coachSize = ImGui.GetWindowSize() / Em;
            Top("副本教练", true, book);
            Coach.DrawCoachPanel(game, game.World.Teaching, snapshot, live);
            return true;
        }
        if (foldedPreparation && CanFoldPreparation(game))
        {
            DrawFoldedPreparation(game);
            return true;
        }
        if (CompactRun(game))
        {
            if (game.ActiveScenario is UmadRun && Plugin.BandSession?.Result?.Result is { } ended)
            {
                if (ImGui.Button($"{ended.Title}   {Band.RoundResult.Clock(ended.Duration)}", new Vector2(Width - 2.5f * Em, 0)))
                {
                    dismissed = Guid.Empty;
                    requestedCard = ended.Id;
                }
                ImGui.SameLine();
                if (Icon(FontAwesomeIcon.EllipsisH, "练习选项与复盘")) page = GlassPage.Tools;
            }
            else if (game.ActiveScenario is UmadRun current)
            {
                var mp = Plugin.Multiplayer;
                var assisted = mp.InSession ? mp.DebugBotControlled : plugin.Controls.LocalAi;
                var shield = mp.InSession ? mp.MySeatProtected : game.GodMode;
                var drill = current.PracticeSlice > 0 ? " " + UmadPracticeDirector.GetSliceSpec(current.Stage, current.PracticeSlice).ShortLabel : "";
                var time = Band.RoundResult.Clock(Plugin.BandSession?.Seconds ?? game.Events.Elapsed);
                var text = $"P{current.Stage}{drill}   {time}   {RoomSeats[(int)game.World.Party.PlayerRole]}" +
                    (assisted ? "  托管" : "") + (shield ? "  无敌" : "") + (game.EventTimeScale == 1 ? "" : $" {game.EventTimeScale:F1}x");
                ImGui.AlignTextToFramePadding();
                if (ImGui.CalcTextSize(text).X > Width - 2.2f * Em) ImGui.TextWrapped(text);
                else { ImGui.TextUnformatted(text); Right(1.85f * Em); }
                if (Icon(FontAwesomeIcon.EllipsisH, "本轮控制与复盘")) page = GlassPage.Tools;
            }
            else if (snapshot != null && game.Zone != UmadZone.Instance)
                Coach.DrawCombat(game, snapshot, book, OpenGuide, () => page = GlassPage.Tools,
                    () => page = GlassPage.Coach);
            else
                DrawRunShortcuts(game, book);
            DrawNotice();
            return true;
        }
        if (game.Zone == null && lobbyPage == LobbyPage.Practice && !Plugin.Multiplayer.InSession && plugin.Cards?.Busy != true)
            return false;
        if (page == GlassPage.Home && CanChooseDrill(game, Plugin.Multiplayer.InSession))
            return false;
        Top("一休尼乐队小帮手", page == GlassPage.Tools, book, fold: CanFoldPreparation(game));
        if (snapshot != null && game.Zone != UmadZone.Instance && !Plugin.Multiplayer.InSession)
        {
            if (ImGui.Button("副本教练  ·  练习 / 复盘 / 点名设置", new Vector2(Width, 0)))
                page = GlassPage.Coach;
        }
        return false;
    }

    private void DrawRunShortcuts(Game game, bool book)
    {
        var time = TimeSpan.FromSeconds(game.Events.Elapsed);
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted($"{game.Zone?.Name}   {(int)time.TotalMinutes:00}:{time.Seconds:00}");
        Right(book ? 3.7f * Em + Gap : 1.85f * Em);
        if (book)
        {
            if (Icon(FontAwesomeIcon.BookOpen, "攻略手册")) OpenGuide();
            ImGui.SameLine();
        }
        if (Icon(FontAwesomeIcon.EllipsisH, "全部练习控制")) page = GlassPage.Tools;
        ImGui.Separator();
        ImGui.BeginDisabled(pending != null || plugin.Controls!.Busy);
        DrawRetryButtons((Width - 2 * Gap) * .36f);
        ImGui.SameLine();
        if (ImGui.Button("战斗轴", new Vector2(Width, 1.85f * Em))) OpenBand(5);
        if (game.Zone == UmadZone.Instance) DrawPlayerControls(game, plugin.Controls!, false);
        ImGui.EndDisabled();
    }

    internal static ControlCommand EnterDuty(string dutyId) =>
        new() { action = "enter", dutyId = dutyId, phaseId = "" };

    private void DrawDutyPicker(GameRuntimeControlAdapter controls, bool atInn, bool busy)
    {
        var choices = controls.PanelDuties;
        var index = Math.Max(0, Array.FindIndex(choices, d => d.Id == lobbyDutyId));
        var empty = choices.Length == 0;
        var player = Plugin.ObjectTable.LocalPlayer;
        var mini = Options.CompactLobby;
        Top("一休尼乐队小帮手", mini: true);
        ImGui.Separator();
        if (mini)
        {
            ImGui.SetNextItemWidth(Width);
            if (ImGui.BeginCombo("##mini-duty", empty ? "暂无副本" : choices[index].Name))
            {
                foreach (var choice in choices)
                    if (ImGui.Selectable(choice.Name, choice.Id == choices[index].Id)) lobbyDutyId = choice.Id;
                ImGui.EndCombo();
            }
        }
        else
        {
            DutyMenu(choices, index, false);
            if (player != null)
            {
                var job = $"{player.ClassJob.ValueNullable?.Name}   Lv.{player.Level}";
                Right(ImGui.CalcTextSize(job).X);
                ImGui.TextColored(Quiet, job);
            }
            ImGui.Spacing();
        }
        if (!atInn) ImGui.TextWrapped("请先进入主城旅馆房间，待场景载入后再选择副本。");
        if (waitingDuty != null)
        {
            ImGui.TextWrapped("等待入场条件恢复 · " + waitingReason);
            if (ImGui.Button("取消等待")) waitingDuty = null;
            return;
        }
        ImGui.BeginDisabled(empty || !atInn || busy);
        var start = mini ? ImGui.Button(busy ? "稍候" : "单人入场", new Vector2(Half, 0))
            : PracticeGlass.Action(busy ? "处理中…" : "进入副本", Width);
        ImGui.EndDisabled();
        if (start && !empty && atInn && !busy)
        {
            Options.LastDuty = lobbyDutyId = choices[index].Id;
            Plugin.Config.Save();
            RequestEntry(lobbyDutyId);
        }
        if (mini)
        {
            ImGui.SameLine();
            if (ImGui.Button("联机房间", new Vector2(Width, 0))) lobbyPage = LobbyPage.Rooms;
            return;
        }
        var third = (Width - Gap * 2) / 3;
        if (ImGui.Button("联机房间", new Vector2(third, 0))) lobbyPage = LobbyPage.Rooms;
        ImGui.SameLine();
        if (ImGui.Button("战斗轴", new Vector2(third, 0))) OpenBand(5);
        ImGui.SameLine();
        if (ImGui.Button("战后复盘", new Vector2(Width, 0))) OpenBand(6);
    }

    internal static bool CanChooseDrill(Game game, bool inRoom) =>
        game.Zone == UmadZone.Instance && game.Mode == SessionMode.Local && !inRoom &&
        game.ManualPulls && game.ZoneReady && game.ActiveScenario == null && !game.CountingDown;

    private void BindPreparation(Game game, GameRuntimeControlAdapter controls)
    {
        if (draftBound && draftOpening == game.Opening) return;
        draftBound = true;
        draftOpening = game.Opening;
        var preview = controls.EntryPreview("umad");
        var previewStage = Array.FindIndex(PracticeEntry.Umad, e => e.Id == preview) + 1;
        if (game.Opening?.Parameters.Scenario is UmadRun run)
        {
            onlyStage = run.SingleStage;
            practiceStage = run.StartingStage;
            PracticeSlice = UmadPracticeDirector.Active.GetSelectedSlice(practiceStage);
            if (Options.StageChoices is { Length: 5 } choices)
            {
                var saved = choices[practiceStage - 1];
                if (saved >= -1 && saved < UmadPracticeDirector.GetSlicesForStage(practiceStage).Count)
                {
                    onlyStage = saved >= 0;
                    PracticeSlice = Math.Max(0, saved);
                }
            }
            if (Options.PreferredJob == Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId)
                practiceSeat = Math.Clamp(Options.LastSeat, -2, 7);
            else practiceSeat = -2;
            practiceMode = 0;
            practiceFreeze = game.World.Teaching.PauseOnMistake;
        }
        else
        {
            Array.Clear(practiceSlices);
            practiceStage = previewStage > 0 ? previewStage : Math.Clamp(Options.LastStage, 1, 5);
            PracticeSlice = previewStage > 0 ? 0 : Options.LastSlice;
            practiceSeat = previewStage > 0 ? -2 : Math.Clamp(Options.LastSeat, -2, 7);
            practiceMode = previewStage > 0 ? 0 : Math.Clamp(Options.LastMode, 0, 3);
            practiceFreeze = Options.LastFreeze;
        }
    }

    private void DrawUmadPreparation(Game game, GameRuntimeControlAdapter controls, bool busy)
    {
        BindPreparation(game, controls);
        var arena = game.Opening?.Parameters.Scenario as UmadRun;
        var chooseArena = arena == null || changingArena;
        Top(chooseArena ? "绝妖星乱舞   /   选择场地" : "绝妖星乱舞   /   练习准备", book: !chooseArena, fold: !chooseArena && CanFoldPreparation(game));
        if (confirm != null)
        {
            ImGui.BeginDisabled(busy);
            ConfirmAction(false, true);
            ImGui.EndDisabled();
            return;
        }
        if (chooseArena)
        {
            ImGui.TextColored(Quiet, "选择大阶段后先就位，再选择练习机制。");
            ImGui.Separator();
            ImGui.BeginDisabled(busy);
            for (var i = 0; i < PracticeEntry.Umad.Length; i++)
            {
                var entry = PracticeEntry.Umad[i];
                var previous = arena == null && Options.LastStage == i + 1 && Options.PreferredJob != 0;
                if (!Row(entry.Id, previous ? entry.Label + "   ·   上次练习" : entry.Label,
                    previous || arena?.StartingStage == i + 1)) continue;
                changingArena = false;
                if (arena?.StartingStage != i + 1) QueueArena(i + 1);
            }
            ImGui.Separator();
            if (ImGui.Button("返回旅馆")) confirm = "leave";
            if (arena != null)
            {
                ImGui.SameLine();
                if (ImGui.Button("取消切换")) changingArena = false;
            }
            ImGui.EndDisabled();
            return;
        }
        ImGui.Separator();
        var hasReview = Plugin.BandSession?.Reviews.Count > 0;
        var toolSize = new Vector2(5.4f * Em, 1.6f * Em);
        var toolsWidth = (toolSize.X + Gap) * (hasReview ? 3 : 2) - Gap;
        var label = PracticeEntry.Umad[practiceStage - 1].Label;
        var fits = ImGui.CalcTextSize(label).X + Gap + toolsWidth <= Width;
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Quiet, label);
        if (fits) Right(toolsWidth);
        ImGui.BeginDisabled(busy);
        if (ImGui.Button("切换场地", toolSize)) changingArena = true;
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (hasReview)
        {
            if (ImGui.Button("战后复盘", toolSize)) OpenBand(6);
            ImGui.SameLine();
        }
        if (ImGui.Button(showPracticeTools ? "收起设置" : "更多设置", toolSize)) showPracticeTools = !showPracticeTools;
        ImGui.Spacing();
        ImGui.BeginDisabled(busy);
        var player = Plugin.ObjectTable.LocalPlayer;
        var drills = UmadPracticeDirector.GetSlicesForStage(practiceStage);
        var scope = PracticeSlice > 0 ? 2 : onlyStage ? 1 : 0;
        var chosen = RangeButtons(scope, drills.Count > 1);
        if (chosen != scope) { PracticeSlice = chosen == 2 ? 1 : 0; onlyStage = chosen != 0; }
        if (PracticeSlice > 0)
        {
            foreach (var spec in drills)
                if (spec.SliceIndex > 0 && Row($"drill-{practiceStage}-{spec.SliceIndex}", Coach.DrillName(spec),
                    PracticeSlice == spec.SliceIndex, spec.Hint, true)) PracticeSlice = spec.SliceIndex;
            var segment = drills[PracticeSlice];
            ImGui.TextWrapped($"{segment.Hint}   本段到点结束，不接后续机制。");
        }
        else ImGui.TextWrapped(onlyStage ? $"P{practiceStage} 开场 → 达成本阶段目标后结算" : $"从 P{practiceStage} 开场连续练至 P5，转阶段不停。");
        practiceMode = 0;
        practiceFreeze = false;
        ImGui.Separator();
        var job = player?.ClassJob.ValueNullable?.Name.ToString() ?? "";
        var third = (Width - Gap * 2) / 3;
        ImGui.SetNextItemWidth(third);
        var seat = practiceSeat < 0 ? practiceSeat == -2 ? "原站位" : "自动" : RoomSeats[practiceSeat];
        if (ImGui.BeginCombo("##seat", job.Length > 0 ? $"{seat} · {job}" : seat))
        {
            for (var i = -2; i < 8; i++)
                if (ImGui.Selectable(i == -2 ? "保留原站位" : i == -1 ? "自动" : RoomSeats[i], practiceSeat == i))
                    practiceSeat = i;
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        if (ImGui.Button("战斗轴", new Vector2(Width, 0))) OpenBand(5);
        DrawPicks(practiceStage);
        DrawHintToggles(practiceStage, practiceSeat);
        ImGui.Spacing();
        var seconds = PullCountdown.Clamp(Plugin.Config.PracticeCountdownSeconds);
        var gap = Gap;
        ImGui.SetNextItemWidth(Width);
        if (ImGui.DragInt("##prepSeconds", ref seconds, .2f, PullCountdown.Minimum, PullCountdown.Maximum, "倒计时  %d 秒", ImGuiSliderFlags.AlwaysClamp))
            Plugin.Config.PracticeCountdownSeconds = seconds = PullCountdown.Clamp(seconds);
        if (ImGui.IsItemDeactivatedAfterEdit()) Plugin.Config.Save();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("左右拖动调整秒数，按住 Ctrl 点击可直接输入。");
        DrawPlayerControls(game, controls, showPracticeTools);
        if (showPracticeTools)
        {
            DrawRetryPreference(game);
            DrawLimitBreak(game, controls, false, gap);
            DrawUmadCredit();
        }
        ImGui.Separator();
        if (ImGui.Button("返回旅馆", new Vector2(6 * Em, 1.85f * Em))) confirm = "leave";
        var choice = new PracticeChoice(practiceStage, PracticeSlice, practiceSeat, practiceMode, practiceFreeze);
        Right(10 * Em);
        ImGui.BeginDisabled(!game.CanPull);
        var start = PracticeGlass.Action(busy || !game.CanPull ? "正在就位…" : $"开始练习  ·  {seconds} 秒", 10 * Em);
        ImGui.EndDisabled();
        if (start && !busy && game.CanPull)
        {
            if (Options.StageChoices is not { Length: 5 }) Options.StageChoices = [-1, -1, -1, -1, -1];
            Options.StageChoices[practiceStage - 1] = PracticeSlice > 0 ? PracticeSlice : onlyStage ? 0 : -1;
            Options.PreferredJob = (int)(player?.ClassJob.RowId ?? 0);
            Options.LastStage = practiceStage;
            Options.LastSlice = PracticeSlice;
            Options.LastSeat = practiceSeat;
            Options.LastMode = practiceMode;
            Options.LastFreeze = practiceFreeze;
            Plugin.Config.Save();
            QueuePractice(choice, true);
        }
        ImGui.EndDisabled();
    }

    private static int RangeButtons(int scope, bool canDrill)
    {
        string[] labels = ["连续开荒", "只练本阶段", "单练机制"];
        var width = (ImGui.GetContentRegionAvail().X - 2 * Gap) / 3;
        for (var i = 0; i < labels.Length; i++)
        {
            if (i > 0) ImGui.SameLine();
            ImGui.BeginDisabled(i == 2 && !canDrill);
            if (PracticeGlass.Choice(labels[i], scope == i, width)) scope = i;
            ImGui.EndDisabled();
        }
        return scope;
    }

    internal void QueueArena(int stage)
    {
        if (stage is < 1 or > 5) return;
        QueuePractice(new(stage, 0, -2, 0, false), false);
    }

    internal readonly record struct PracticeChoice(int Stage, int Slice, int Seat, int Mode, bool Freeze);

    internal void QueuePractice(PracticeChoice choice, bool countdown)
    {
        if (pending != null || plugin.Controls is not { } controls) return;
        var game = Plugin.Game;
        if (!CanChooseDrill(game, Plugin.Multiplayer.InSession) || controls.Busy) return;
        var opening = game.Opening;
        var phase = PracticeEntry.Umad[choice.Stage - 1].Id;
        pending = () =>
        {
            if (game.Opening != opening || !CanChooseDrill(game, Plugin.Multiplayer.InSession) || controls.Busy ||
                controls.SelectedDuty()?.id != "umad")
            {
                Notice("练习状态已变化，请重新选择。", true, PracticeFault.Stale);
                return;
            }
            if (choice.Seat != -2 && NpcControlService.For(game).PlayerRoleOverride != choice.Seat)
                controls.BeginFromPanel(new() { action = "setPlayerRole", dutyId = "umad", role = choice.Seat },
                    result => { if (result.Succeeded) Prepare(); else Notice(result.Message, true); });
            else Prepare();
        };

        void Prepare()
        {
            if (game.Opening != null && controls.SelectedPhase == phase)
            {
                Ready();
                return;
            }
            controls.BeginFromPanel(new()
            {
                action = "start", dutyId = "umad", phaseId = phase,
                rerollOnRetry = opening == null ? Options.Reroll : game.RerollOnRetry,
                seed = game.RerollOnRetry ? Random.Shared.Next(1, int.MaxValue) :
                    opening?.Parameters.Seed ?? Random.Shared.Next(1, int.MaxValue)
            }, result =>
            {
                if (!result.Succeeded) { Notice(result.Message, true, PracticeFault.ForCommand("start")); return; }
                Ready();
            });
        }

        void Ready()
        {
            if (!CanChooseDrill(game, Plugin.Multiplayer.InSession) || game.Opening == null ||
                controls.SelectedPhase != phase) return;
            if (game.Opening.Parameters.Scenario is UmadRun prepared) prepared.SingleStage = onlyStage;
            if (opening == null)
            {
                game.GodMode = Options.LastProtected;
                game.EventTimeScale = Options.LastSpeed is .5f or .75f or 1f or 1.25f or 1.5f or 2f ? Options.LastSpeed : 1f;
            }
            if (choice.Mode == 0)
            {
                game.World.Teaching.Enabled = false;
                game.World.Teaching.BriefEnabled = false;
                game.World.Teaching.PauseOnMistake = false;
            }
            if (choice.Mode > 0)
            {
                game.World.Teaching.Enabled = true;
                Coach.ApplyMode(game, choice.Mode, choice.Freeze);
            }
            var director = UmadPracticeDirector.Active;
            director.OnlyStage = onlyStage;
            director.SkipCountdownOnce = false;
            director.SetSelectedSlice(choice.Stage, choice.Slice);
            director.ClearDrillBanner();
            if (!countdown) draftBound = false;
            draftOpening = game.Opening;
            if (countdown && game.CanPull) Send("pull", dutyId: "umad");
            else Notice(countdown ? "队伍尚未就绪，请稍后点击开始练习。" : game.OpeningNotice);
        }
    }

    private void DutyMenu((string Id, string Name)[] choices, int index, bool small)
    {
        var label = choices.Length == 0 ? "暂无可用副本" : choices[index].Name;
        Label(label, small ? 1 : 1.48f);
        if (ImGui.IsItemClicked()) ImGui.OpenPopup("duties");
        ImGui.SameLine();
        if (Icon(FontAwesomeIcon.ChevronDown, "选择副本")) ImGui.OpenPopup("duties");
        if (!ImGui.BeginPopup("duties")) return;
        foreach (var choice in choices)
            if (ImGui.Selectable(choice.Name, choice.Id == choices[index].Id)) lobbyDutyId = choice.Id;
        ImGui.EndPopup();
    }

}
