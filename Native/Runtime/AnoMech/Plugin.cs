using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using AnoMech.Cn;
using AnoMech.Control;
using AnoMech.Scenarios.Ucob.P5Exaflares;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Implementations.Interop;
using AnoMech.Core.Native.Implementations.Pointers;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Multiplayer;
using AnoMech.Windows;
using Dalamud.Game.Command;
using Dalamud.Game.DutyState;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using Moniqi.Control.Protocol;
using CSFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace AnoMech;

public sealed class Plugin : IDalamudPlugin
{
    internal static EmbeddedJobEngine.Preparation? PracticeEngines { get; private set; }
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static ISigScanner SigScanner { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInterop { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IToastGui ToastGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IGameConfig GameConfig { get; private set; } = null!;

    internal static Band.BandSession? BandSession { get; private set; }
    private const string CommandName = "/isshoni";
    private readonly System.Collections.Generic.List<string> registeredCommands = new();
    private readonly object lifetime = new();
    private bool disposed;
    private bool practiceStarted;
    private string? practiceUnavailable = "正在初始化练习功能。";

    internal static Configuration Config { get; private set; } = null!;
    internal static Game Game { get; private set; } = null!;
    internal static PracticeLoop Practice { get; private set; } = null!;
    internal static MultiplayerManager Multiplayer { get; private set; } = null!;
    internal RunController Runs { get; private set; } = null!;

    private readonly WindowSystem windowSystem = new("Moniqi");

    // Plugin-lifetime singletons, static like the PluginServices above so sim code reaches them
    // without a Plugin reference.
    internal static LogManager LogManager { get; private set; } = null!;
    private ClientBridgeWindow BridgeWindow { get; init; } = null!;
    private FailureBanner? FailureBanner { get; set; }
#if DEBUG
    private DamageDebugWindow? DamageDebugWindow { get; set; }
#endif

    [PluginService] internal static INamePlateGui NamePlates { get; private set; } = null!;
    internal static PracticePresentation? Presentation { get; private set; }

    private ControlRuntime? runtimeControl;
    internal DiagnosticSnapshot? LastFault => runtimeControl?.LastFault;
    internal void ReportFault(PracticeFault fault, Exception? error = null)
    {
        if (runtimeControl?.RecordFault(fault, error) == true)
            DiagnosticLog.Warn(error == null ? fault.Summary : $"{fault.Summary} {error}");
    }
    private ClientCombatRuntime? combatRuntime;
    internal GameRuntimeControlAdapter? Controls { get; private set; }
    internal static GameRuntimeControlAdapter? ActiveControls { get; private set; }
    internal Starlit.Stage.CardRoomController? Cards { get; private set; }
    private CombatCalibrationControl? calibrationControl;

    public Plugin()
    {
        try
        {
            Config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
            runtimeControl = new ControlRuntime(() => Framework.IsInFrameworkUpdateThread, TimeSpan.FromMilliseconds(100));
            if (PluginInterface.InstalledPlugins.Any(p => p.IsLoaded && p.InternalName is "tataruhelper" or "AnoMech"))
                throw new InvalidOperationException("请先停用原版练习插件，避免同时加载两套练习环境。");
            BridgeWindow = new ClientBridgeWindow(() => practiceUnavailable, this);
            windowSystem.AddWindow(BridgeWindow);
            windowSystem.AddWindow(BridgeWindow.CreateAdventureWindow());
            if (!RegisterCommand(CommandName, "打开一休尼乐队小帮手。"))
                throw new InvalidOperationException("/isshoni 已被占用。");
            PluginInterface.UiBuilder.Draw += DrawPracticeUi;
            PluginInterface.UiBuilder.Draw += BridgeWindow.DrawActionLab;
            PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
            PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
            Framework.Update += InitializePractice;
        }
        catch (Exception error)
        {
            Log.Error($"[Plugin] Load failed during construction {PracticeFault.Load.Summary} {error}");
            Dispose();
            throw;
        }
    }

    private bool RegisterCommand(string command, string help)
    {
        if (!CommandManager.AddHandler(command, new CommandInfo(OnCommand) { HelpMessage = help })) return false;
        registeredCommands.Add(command);
        return true;
    }

    private void InitializePractice(IFramework framework)
    {
        lock (lifetime)
        {
            Framework.Update -= InitializePractice;
            if (disposed) return;
            try
            {
                practiceStarted = true;
                StartPracticeRuntime();
                practiceUnavailable = (Natives.Zone as UnavailablePracticeZone)?.Reason;
                if (practiceUnavailable != null)
                {
                    ReportFault(PracticeFault.Compatibility);
                    practiceUnavailable = PracticeFault.Compatibility.WithDetail(practiceUnavailable);
                }
                else if (CnBuildBinding.VerifiedFramework == "soil")
                {
                    try
                    {
                        Cards = new(this);
                        if (!RegisterCommand("/ddz", "在旅馆进入斗地主牌室。/ddz help 查看操作，/ddz leave 离场。"))
                            DiagnosticLog.Warn("[GameHall] /ddz is taken. Use /isshoni ddz.");
                    }
                    catch (Exception error) { Log.Error(error, "Unable to initialize the card room."); }
                }
            }
            catch (Exception error)
            {
                var fault = CnBuildBinding.FailureOf(error) switch
                {
                    CnBuildBinding.Mismatch.Game => PracticeFault.GameBuild,
                    CnBuildBinding.Mismatch.Framework => PracticeFault.FrameworkBuild,
                    CnBuildBinding.Mismatch.Structs => PracticeFault.StructsBuild,
                    CnBuildBinding.Mismatch.Plugin => PracticeFault.PluginTarget,
                    CnBuildBinding.Mismatch.Dependency => PracticeFault.FrameworkDependency,
                    CnBuildBinding.Mismatch.Version => PracticeFault.FrameworkVersion,
                    _ => PracticeFault.Initialize,
                };
                runtimeControl!.RecordFault(fault, error);
                practiceUnavailable = fault.WithDetail(CnClientRelease.DescribeCompatibilityFailure(error.Message));
                Log.Warning($"[Moniqi] {fault.Summary} {error}");
                try { StopPracticeRuntime(); }
                finally { runtimeControl!.ReportCompatibilityFailure(practiceUnavailable); }
            }
        }
    }

    private void StartPracticeRuntime()
    {
        DiagnosticLog.Initialize();
        // Legacy demonstration preferences must never take control of a fresh practice.
        AnoMech.Core.SimObjects.DebugBotControl.Enabled = false;
        AnoMech.Scenarios.Umad.UmadPracticeDirector.Active.Mode =
            AnoMech.Scenarios.Umad.UmadPracticeSelectionMode.SmartRotation;

        LogManager = new LogManager();
        if (Config.EnableEventLogging) LogManager.Open();

        GameNatives.Install();
        PracticeEngines = new();
        _ = PracticeEngines.Start();
        Game = new Game { ManualPulls = true, PreparingCombatEngine = () => PracticeEngines?.Preparing == true };
        Game.OpeningPrepared += () => PracticeEngines?.Start();
        Game.OpeningPrepared += ShowPracticeControls;
        Game.InstanceEntered += (zone, mode) =>
        {
            if (zone is Scenarios.Umad.UmadZone || mode != SessionMode.Local)
            {
                Game.World.Teaching.Enabled = false;
                Game.World.Teaching.BriefEnabled = false;
                Game.World.Teaching.PauseOnMistake = false;
            }
            ShowPracticeControls();
        };
        Game.ResetRequested += Core.Game.PullCountdown.Stop;
        Game.InstanceExited += Core.Game.PullCountdown.Stop;
        Presentation = new PracticePresentation(Game);
        Practice = new PracticeLoop(Game);
        Multiplayer = new MultiplayerManager();
        BandSession = new(Game, PluginInterface.GetPluginConfigDirectory());
        Runs = new RunController(Game, Multiplayer);
        if (Config.EnableUserActions) Natives.UserActions.Enable();
        FailureBanner = new FailureBanner();
        windowSystem.AddWindow(FailureBanner);
#if DEBUG
        DamageDebugWindow = new DamageDebugWindow(this);
        windowSystem.AddWindow(DamageDebugWindow);
#endif

        if (Config.OpenSimMenuOnInn && ZoneControl.IsInInn())
            BridgeWindow.IsOpen = true;

        ClientState.TerritoryChanged += OnTerritoryChanged;
        ClientState.Logout += OnLogout;
        DutyState.DutyStarted += OnDutyStarted;
        DutyState.DutyWiped += OnDutyWiped;
        DutyState.DutyCompleted += OnDutyCompleted;

        // Initialize Pointers
        EventObjectManagerPointers.Initialize();
        GameMainPointers.Initialize();
        ModelContainerPointers.Initialize();
        PacketDispatcherPointers.Initialize();
        ResolvedStringPointers.Initialize();

        var controlledDuties = DutyRegistry.Local(Game);
        combatRuntime = new ClientCombatRuntime(Game);
        Multiplayer.AssistedDragonsongInput = combatRuntime.ActForAssistedSeat;
        calibrationControl = new CombatCalibrationControl(PluginInterface.GetPluginConfigDirectory());
        DiagnosticLog.Info("[Plugin] constructed OK -- all hooks and pointers initialized.");
        Framework.Update += OnFrameworkUpdate;
        Controls = new GameRuntimeControlAdapter(Game, controlledDuties, calibrationControl, combatRuntime, MainWindow.StartDesktopScenario, Runs.Reset)
        {
            CardRoomActive = () => Cards?.Busy == true
        };
        ActiveControls = Controls;
        runtimeControl!.Attach(Controls);
    }

    public void Dispose()
    {
        lock (lifetime)
        {
            if (disposed) return;
            disposed = true;
            Framework.Update -= InitializePractice;
            Core.Game.PullCountdown.Stop();
            PluginInterface.UiBuilder.Draw -= DrawPracticeUi;
            if (BridgeWindow != null) PluginInterface.UiBuilder.Draw -= BridgeWindow.DrawActionLab;
            PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
            PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
            foreach (var command in registeredCommands) CommandManager.RemoveHandler(command);
            try { StopPracticeRuntime(); }
            finally
            {
                windowSystem.RemoveAllWindows();
                BridgeWindow?.Dispose();
                runtimeControl?.Dispose();
            }
        }
    }

    private void StopPracticeRuntime()
    {
        if (!practiceStarted) return;
        practiceStarted = false;
        Framework.Update -= OnFrameworkUpdate;
        ClientState.TerritoryChanged -= OnTerritoryChanged;
        ClientState.Logout -= OnLogout;
        DutyState.DutyStarted -= OnDutyStarted;
        DutyState.DutyWiped -= OnDutyWiped;
        DutyState.DutyCompleted -= OnDutyCompleted;
        try
        {
            if (FailureBanner != null) windowSystem.RemoveWindow(FailureBanner);
#if DEBUG
            if (DamageDebugWindow != null) windowSystem.RemoveWindow(DamageDebugWindow);
#endif
            try { Cards?.Dispose(); }
            catch (Exception error) { Log.Error(error, "Card room cleanup failed."); }
            Cards = null;
            Presentation?.Dispose();
            Presentation = null;
            ActiveControls = null;
            calibrationControl?.Dispose();
            combatRuntime?.Dispose();
            PracticeEngines?.Dispose();
            PracticeEngines = null;
            TimelineDebug.Shutdown();
            BandSession?.Dispose();
            BandSession = null;
            Multiplayer?.Dispose();
            Game?.Dispose();
            Natives.Dispose();
            LogManager?.Dispose();
            FailureBanner?.Dispose();
#if DEBUG
            DamageDebugWindow?.Dispose();
#endif
        }
        finally
        {
            try { ZoneControl.Current?.Dispose(); }
            finally { DiagnosticLog.Shutdown(); }
        }
    }

    private unsafe void OnFrameworkUpdate(IFramework framework)
    {
        // FrameDeltaTime, not framework.UpdateDelta: UpdateDelta is wall-clock
        // truncated to whole ms, so summing it drifts. FrameDeltaTime is the
        // full-precision delta the game ticks its own animations with.
        var fw = CSFramework.Instance();
        if (fw == null) return;
        var timingStart = System.Diagnostics.Stopwatch.GetTimestamp();
        EmbeddedJobEngine.Timing.BeginFrame();
        // First: the zone guard must run when Game.Tick is paused or throwing.
        try { Natives.Tick(fw->FrameDeltaTime); }
        catch (Exception e)
        {
            ReportFault(PracticeFault.Native, e);
            runtimeControl?.ObservationLost(e, PracticeFault.Native);
            return;
        }

        // Both ticks reach code driven by whatever a relay sent; neither may take the frame
        // pump down.
        try { Runs.Tick(); }
        catch (Exception e) { ReportFault(PracticeFault.Run, e); }
        var timingGame = System.Diagnostics.Stopwatch.GetTimestamp();
        // A stalled frame (a block's start loads 1.5-3s) would fire every overdue event at once and start the
        // follow-ups late, skewing mechanics against each other: P2 Sanctity II's storms resolved before the stake
        // and wiped the party (2026-11-13). Only hold music for time dropped after countdown compensation.
        var simDelta = fw->FrameDeltaTime;
        if (simDelta > MaxSimFrame && Game.Mode == SessionMode.Local && Game.ActiveScenario != null && !Game.Paused)
        {
            var step = Core.Game.PullCountdown.FrameStep(Game, simDelta, MaxSimFrame);
            if (step < simDelta)
            {
                try { Game.World.HoldBgm(simDelta - step); }
                catch (Exception e) { ReportFault(PracticeFault.Music, e); }
                DiagnosticLog.Info($"[PracticeFrame] Held a {simDelta:F2}s frame to {step:F2}s of fight time.");
                simDelta = step;
            }
        }
        try { Presentation?.Tick(); }
        catch (Exception e) { ReportFault(PracticeFault.Presentation, e); }
        try { BridgeWindow.DispatchLabInput(); }
        catch (Exception e) { ReportFault(PracticeFault.Panel, e); }
        try { Game.Tick(simDelta); }
        catch (Exception e) { ReportFault(PracticeFault.Simulation, e); }
        var timingAfterGame = Stopwatch.GetTimestamp();
        try { Cards?.Tick(fw->FrameDeltaTime); }
        catch (Exception e) { Log.Error(e, "Card room update failed."); }
        try { if (Cards?.Busy != true) SpectatorCamera.Tick(); }
        catch (Exception e) { ReportFault(PracticeFault.Camera, e); }
#if DEBUG
        try { DamageDebugWindow.Instance?.Tick(fw->FrameDeltaTime); }
        catch (Exception e) { DiagnosticLog.Warn($"[Plugin] DamageDebugWindow.Tick threw: {e}"); }
#endif
        try
        {
            Multiplayer.Tick(fw->FrameDeltaTime);
        }
        catch (Exception e) { ReportFault(PracticeFault.Multiplayer, e); }
        try { Core.Game.PullCountdown.Tick(); }
        catch (Exception e) { ReportFault(PracticeFault.Countdown, e); }
        var timingControl = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            runtimeControl?.Tick();
            BridgeWindow.Tick();
            BandSession?.Tick();
            if (runtimeControl != null && runtimeControl.SnapshotsCaptured != observedControlSnapshots)
            {
                observedControlSnapshots = runtimeControl.SnapshotsCaptured;
                var now = Environment.TickCount64;
                if (runtimeControl.LastSnapshotMilliseconds >= 16 && now >= nextSnapshotTimingReport)
                {
                    nextSnapshotTimingReport = now + 5000;
                    DiagnosticLog.Warn($"[ControlSnapshot] Capture and copy took {runtimeControl.LastSnapshotMilliseconds:F2}ms.");
                }
            }
        }
        catch (Exception e) { ReportFault(PracticeFault.Control, e); }
        var timingEnd = Stopwatch.GetTimestamp();
        if (Game.CombatSession is { Ended: false } session &&
            Stopwatch.GetElapsedTime(timingStart, timingEnd).TotalMilliseconds >= 25)
        {
            var elapsed = Game.Events.Elapsed;
            var remaining = Game.Opening is { } opening ? opening.Remaining :
                (session.OpeningCountdownDue ?? 0) - elapsed;
            var nearPull = remaining is >= -1f and <= .25f && Game.Opening == null;
            var now = Environment.TickCount64;
            // Reserve a separate sample for the pull, even after a slow countdown frame.
            if (now >= (nearPull ? nextPullTimingReport : nextSlowTimingReport))
            {
                if (nearPull) nextPullTimingReport = now + 1000;
                else nextSlowTimingReport = now + 2000;
                var stage = nearPull ? "pull" : remaining > 0 ? "countdown" : Game.Opening != null ? "waiting" : "run";
                DiagnosticLog.Warn($"[PracticeSlowFrame] mode={Game.Mode} stage={stage} elapsed={elapsed:F3} remaining={remaining:F3} " +
                    $"totalMs={Stopwatch.GetElapsedTime(timingStart, timingEnd).TotalMilliseconds:F2} " +
                    $"nativeMs={Stopwatch.GetElapsedTime(timingStart, timingGame).TotalMilliseconds:F2} " +
                    $"gameMs={Stopwatch.GetElapsedTime(timingGame, timingAfterGame).TotalMilliseconds:F2} " +
                    $"roomAndUiMs={Stopwatch.GetElapsedTime(timingAfterGame, timingControl).TotalMilliseconds:F2} " +
                    $"controlMs={Stopwatch.GetElapsedTime(timingControl, timingEnd).TotalMilliseconds:F2} " +
                    $"engineMs={EmbeddedJobEngine.Timing.FrameMs:F2} created={EmbeddedJobEngine.Timing.FrameCreates} reused={EmbeddedJobEngine.Timing.FrameReused}");
            }
        }
        if (Game.ActiveScenario != null)
        {
            timingFrames++;
            timingSeconds += fw->FrameDeltaTime;
            timingMaxFrame = Math.Max(timingMaxFrame, fw->FrameDeltaTime);
            timingNativeMs += System.Diagnostics.Stopwatch.GetElapsedTime(timingStart, timingGame).TotalMilliseconds;
            timingGameMs += System.Diagnostics.Stopwatch.GetElapsedTime(timingGame, timingControl).TotalMilliseconds;
            var controlFrameMs = System.Diagnostics.Stopwatch.GetElapsedTime(timingControl, timingEnd).TotalMilliseconds;
            timingControlMs += controlFrameMs;
            timingWorstControlMs = Math.Max(timingWorstControlMs, controlFrameMs);
            if (Environment.TickCount64 >= nextFrameTimingReport)
            {
                nextFrameTimingReport = Environment.TickCount64 + 1000;
                DiagnosticLog.Info($"[PracticeFrame] frames={timingFrames} seconds={timingSeconds:F3} maxFrame={timingMaxFrame:F3} nativeMs={timingNativeMs:F2} gameMs={timingGameMs:F2} controlMs={timingControlMs:F2} worstControlMs={timingWorstControlMs:F2}; engine {AnoMech.Control.EmbeddedJobEngine.Timing.Drain()}.");
                timingWorstControlMs = 0;
                timingFrames = 0;
                timingSeconds = timingMaxFrame = 0;
                timingNativeMs = timingGameMs = timingControlMs = 0;
            }
        }
        else
        {
            timingFrames = 0;
            timingSeconds = timingMaxFrame = 0;
            timingNativeMs = timingGameMs = timingControlMs = 0;
        }
    }

    private long observedControlSnapshots, nextSnapshotTimingReport;
    // The most fight time one frame may advance (a 4 fps frame); see OnFrameworkUpdate.
    private const float MaxSimFrame = .25f;
    private long nextFrameTimingReport;
    private long nextSlowTimingReport, nextPullTimingReport;
    private int timingFrames;
    private double timingSeconds, timingMaxFrame, timingNativeMs, timingGameMs, timingControlMs, timingWorstControlMs;

    private void OnTerritoryChanged(uint territory)
    {
        ZoneControl.NoteTerritoryChanged(territory);
        var row = DataManager.GetExcelSheet<TerritoryType>()?.GetRowOrDefault(territory);
        var isInn = row?.TerritoryIntendedUse.RowId == 2; // TerritoryIntendedUse.Inn
        if (!isInn)
        {
            var name = row?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
            LogManager.LogEnterInstance(territory, name);
        }

        if (!isInn)
        {
            if (Game?.Zone == null) BridgeWindow.IsOpen = false;
            return;
        }
        if (Config.OpenSimMenuOnInn)
            BridgeWindow.IsOpen = true;
    }

    private void OnLogout(int type, int code)
    {
        ZoneControl.NoteLogout(type, code);
        BridgeWindow.ClearOnLogout();
        Cards?.Logout();
        if (Multiplayer?.InSession == true) Multiplayer.LeaveSession();
    }

    private void OnDutyStarted(IDutyStateEventArgs args)
        => LogManager.LogCombatStart(args.TerritoryType.RowId);

    private void OnDutyWiped(IDutyStateEventArgs args)
        => LogManager.LogCombatEnd(args.TerritoryType.RowId, wipe: true);

    private void OnDutyCompleted(IDutyStateEventArgs args)
        => LogManager.LogCombatEnd(args.TerritoryType.RowId, wipe: false);

    private void OnCommand(string command, string args) => Framework.Run(() => ExecuteCommand(command, args));

    private void ExecuteCommand(string command, string args)
    {
        if (disposed) return;
        args = args.Trim();
        if (command == "/ddz" || args == "ddz" || args.StartsWith("ddz ", StringComparison.Ordinal))
        {
            if (Cards == null) ChatGui.Print("[一休尼乐队小帮手] 请使用带有游戏大厅的橙月版本。");
            else Cards.Enqueue(command == "/ddz" ? args : args[3..]);
            return;
        }
        switch (args.Trim())
        {
            case "light" or "heavy" or "step" or "comet" or "blade":
                BridgeWindow.LabCommand(args.Trim());
                break;
            case "rooms":
                if (Game?.Zone != null || Cards?.Busy == true)
                    ChatGui.Print("[一休尼乐队小帮手] 请先返回旅馆，再打开联机房间。");
                else BridgeWindow.OpenRooms();
                break;
            case "leave":
                if (practiceUnavailable is { } reason) ChatGui.Print($"[一休尼乐队小帮手] {reason}");
                else if (Cards?.Busy == true) Cards.Enqueue("leave");
                else if (Game?.Zone != null || Multiplayer.InSession) BridgeWindow.ConfirmLeave();
                else Runs.Leave();
                break;
            // Dragonsong's FFLogs numbers and the bots' fight (Sources/DSR-SIM-PLAN.md); read at the
            // next phase start.
            case "numbers on" or "numbers off":
                Config.DragonsongRealDamage = args.Trim() == "numbers on";
                Config.Save();
                DiagnosticLog.Info($"龙诗数值与队友战斗：{(Config.DragonsongRealDamage ? "开（下次开始生效）" : "关")}");
                break;
            default:
                BridgeWindow.Toggle();
                break;
        }
    }

    private void ShowPracticeControls() => BridgeWindow.IsOpen = Cards?.Busy != true;

    private void DrawPracticeUi()
    {
        try { MechanicTeachingOverlay.Draw(); }
        catch (Exception error) { DiagnosticLog.Warn($"[PracticeUI] Teaching draw failed: {error.Message}"); }
        if (Game?.TeachingPaused == true && !BridgeWindow.IsOpen) BridgeWindow.IsOpen = true;
        windowSystem.Draw();
        if (BandSession != null) BridgeWindow.DrawOutcome(BandSession);
        if (BandSession is { Live: true } session) BridgeWindow.DrawBandHint(session);
    }

    public void ToggleConfigUi() => BridgeWindow?.OpenSettings();
    public void ToggleMainUi() => BridgeWindow?.Toggle();

    internal bool TryUseQuickMedicine(out string reason)
    {
        if (combatRuntime == null)
        {
            reason = "战斗模型还没有初始化。";
            return false;
        }
        return combatRuntime.TryUseQuickMedicine(out reason);
    }

    public void OpenSettings()
    {
        if (BridgeWindow == null) return;
        BridgeWindow.IsOpen = true;
        BridgeWindow.BringToFront();
    }
}
