using System;
using AnoMech.Offline;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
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
using CSFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace AnoMech;

public sealed class Plugin : IAsyncDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static ISigScanner SigScanner { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInterop { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IToastGui ToastGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IGameConfig GameConfig { get; private set; } = null!;

    [PluginService] internal static ITitleScreenMenu TitleScreenMenu { get; private set; } = null!;
    internal Offline.OfflineSession? Offline { get; private set; }
    private Dalamud.Interface.IReadOnlyTitleScreenMenuEntry? offlineTitleEntry;

    private const string CommandName = "/anomech";
    private const string FluffyCommand = "/fluffysim";
    private const string CommandAlias = "/ano";
    private bool commandsRegistered;
    private volatile bool disposing;

    internal static Configuration Config { get; private set; } = null!;
    internal static Game Game { get; private set; } = null!;
    internal static PracticeLoop Practice { get; private set; } = null!;
    internal static MultiplayerManager Multiplayer { get; private set; } = null!;
    internal RunController Runs { get; private set; } = null!;
    private Capture.CaptureCommands? Captures { get; set; }

    private readonly WindowSystem windowSystem = new("AnoMech");

    // Plugin-lifetime singletons, static like the PluginServices above so sim code reaches them
    // without a Plugin reference.
    internal static LogManager LogManager { get; private set; } = null!;
    private ConfigWindow ConfigWindow { get; init; }
    internal static MainWindow MainWindow { get; private set; } = null!;
    private FailureBanner? FailureBanner { get; init; }
    internal Postmortem.Live.PostmortemService Postmortem { get; private set; } = null!;
    internal PostmortemWindow PostmortemWindow { get; private set; } = null!;
    internal Postmortem.Stats.RaidRecord RaidRecord { get; private set; } = null!;
    internal RaidRecordWindow RaidRecordWindow { get; private set; } = null!;
#if DEBUG
    private DamageDebugWindow DamageDebugWindow { get; init; }
#endif

    private OpcodeUpdater? opcodeUpdater;

    public Plugin()
    {
        if (PluginInterface.InstalledPlugins.Any(p => p.IsLoaded && (p.InternalName is "AnoMech" or "FluffySim")))
            throw new InvalidOperationException("Disable the existing AnoMech/FluffySim plugin before loading FluffySim.");
        // First, so every subsequent construction step's own logging is captured from the start.
        DiagnosticLog.Initialize();
        try
        {
            Config = ConfigurationMigration.Load(PluginInterface.ConfigFile, () => PluginInterface.GetPluginConfig() as Configuration);

            LogManager = new LogManager();
            if (Config.EnableEventLogging) LogManager.Open();

            GameNatives.Install();
            opcodeUpdater = new OpcodeUpdater();
            Game = new Game();
            Practice = new PracticeLoop(Game) { AutoDisableAutoRestart = Config.AutoDisableAutoRestart };
            Multiplayer = new MultiplayerManager();
            Runs = new RunController(Game, Multiplayer);
            Captures = new Capture.CaptureCommands(Runs, Game);
            if (Config.EnableUserActions) Natives.UserActions.Enable();
            Postmortem = new Postmortem.Live.PostmortemService();
            PostmortemWindow = new PostmortemWindow(Postmortem, OpenSettings);
            RaidRecord = new Postmortem.Stats.RaidRecord(Postmortem);
            RaidRecordWindow = new RaidRecordWindow(RaidRecord);
            ConfigWindow = new ConfigWindow(this);
            MainWindow = new MainWindow(this);

            windowSystem.AddWindow(ConfigWindow);
            windowSystem.AddWindow(MainWindow);
            windowSystem.AddWindow(PostmortemWindow);
            windowSystem.AddWindow(RaidRecordWindow);
            windowSystem.AddWindow(new PartyFinderRecordWindow(RaidRecord));
            windowSystem.AddWindow(MainWindow.ScenarioPanel);
            windowSystem.AddWindow(MainWindow.PartyPanel);
            windowSystem.AddWindow(new Windows.Learn.LearnPanelWindow());
            FailureBanner = new FailureBanner();
            windowSystem.AddWindow(FailureBanner);
#if DEBUG
            DamageDebugWindow = new DamageDebugWindow(this);
            windowSystem.AddWindow(DamageDebugWindow);
#endif

            if (Config.OpenSimMenuOnInn && ZoneControl.IsInInn())
                MainWindow.IsOpen = true;

            CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
            {
                HelpMessage = "Open FluffySim. Subcommands: config, mp, start, reset, leave, snapshot <label>, dump <scenario> [strat] | dump stop, record start [label] | record stop, wipe [log file], stats [First Last[@World]]"
            });
            CommandManager.AddHandler(CommandAlias, new CommandInfo(OnCommand)
            {
                HelpMessage = "Alias for /anomech"
            });
            CommandManager.AddHandler(FluffyCommand, new CommandInfo(OnCommand) { HelpMessage = "Open FluffySim; /anomech and /ano remain supported." });
            commandsRegistered = true;
            StartOffline();

            PluginInterface.UiBuilder.Draw += windowSystem.Draw;
            PluginInterface.UiBuilder.Draw += ApocalypseRenderer.Draw;
            PluginInterface.UiBuilder.Draw += Windows.Learn.LearnOverlay.Draw;
            Framework.Update += OnFrameworkUpdate;

            PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
            PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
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
            TerritoryResidentPointers.Initialize();

            Log.Information($"===A cool log message from {PluginInterface.Manifest.Name}===");
            // The diagnostic log's own header is written before any hook exists, so it alone
            // doesn't prove a load succeeded.
            DiagnosticLog.Info("[Plugin] constructed OK -- all hooks and pointers initialized.");
        }
        catch (Exception)
        {
            // Dalamud never disposes an instance whose constructor threw; the log writer's open
            // handle would then block every later load from rotating the active log.
            Log.Warning("[Plugin] Load failed during construction -- tearing down partial state.");
            try
            {
                Dispose();
            }
            catch (Exception teardown)
            {
                Log.Warning($"[Plugin] Partial teardown after failed load threw: {teardown.Message}");
            }
            throw;
        }
    }

    public Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // Dalamud keeps this plugin's services and hooks until this completes, so an unload during a
    // stay leaves it as the Leave button does and frames tick on until the guarded lift is done.
    public async ValueTask DisposeAsync()
    {
        var since = Stopwatch.GetTimestamp();
        try
        {
            while (!await Framework.RunOnFrameworkThread(() => DisposeOnceOutOfStay(since)))
                await Framework.DelayTicks(1);
        }
        catch (OperationCanceledException)
        {
            // The game began closing mid-wait.
            await Framework.RunOnFrameworkThread(Dispose);
        }
    }

    // Leaving and the check share one callback, so no tick can start another stay in between.
    // The lift dies by itself well inside the timeout when it can't verify the inn.
    private bool DisposeOnceOutOfStay(long since)
    {
        if (ZoneControl.Current is { } zone && !Framework.IsFrameworkUnloading
            && Stopwatch.GetElapsedTime(since) < UnloadLiftTimeout)
        {
            if (zone.IsActive)
            {
                Log.Information("[Plugin] Unloaded during a stay -- leaving it before teardown.");
                Game?.LeaveNow();
                zone.Revert();
            }
            if (ZoneControl.GuardArmed) return false;
        }
        Dispose();
        return true;
    }

    private static readonly TimeSpan UnloadLiftTimeout = TimeSpan.FromSeconds(10);

    // Null-tolerant throughout: the constructor's failure path calls this on a half-built
    // instance, where anything past the throwing step was never assigned.
    private void Dispose()
    {
        disposing = true;
        try
        {
            Offline?.CloseGameIfStarted();
            DisposeSubsystems();
        }
        finally
        {
            try { (Natives.ClientClock as IDisposable)?.Dispose(); }
            catch (Exception e) { Log.Warning($"[Plugin] Handing back the client clock threw: {e.Message}"); }
            try { if (Game is { } game) game.CancelPause(); }
            finally { ZoneControl.Current?.Dispose(); }
        }

        // Last, so it captures every other subsystem's teardown logging before the DLL unloads.
        DiagnosticLog.Shutdown();
    }

    private void DisposeSubsystems()
    {
        if (offlineTitleEntry != null) TitleScreenMenu.RemoveEntry(offlineTitleEntry);
        Offline?.Dispose();
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.Draw -= ApocalypseRenderer.Draw;
        PluginInterface.UiBuilder.Draw -= Windows.Learn.LearnOverlay.Draw;
        Windows.Learn.LearnFonts.Dispose();
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        ClientState.TerritoryChanged -= OnTerritoryChanged;
        ClientState.Logout -= OnLogout;
        DutyState.DutyStarted -= OnDutyStarted;
        DutyState.DutyWiped -= OnDutyWiped;
        DutyState.DutyCompleted -= OnDutyCompleted;

        windowSystem.RemoveAllWindows();

        TimelineDebug.Shutdown();
        Captures?.Dispose();
        PostmortemWindow?.Dispose();
        RaidRecord?.Dispose();
        Postmortem?.Dispose();
        Multiplayer?.Dispose();
        Game?.Dispose();
        Natives.Dispose();
        opcodeUpdater?.Dispose();
        LogManager?.Dispose();
        ConfigWindow?.Dispose();
        MainWindow?.Dispose();
        FailureBanner?.Dispose();
#if DEBUG
        DamageDebugWindow?.Dispose();
#endif

        if (commandsRegistered)
        {
            CommandManager.RemoveHandler(CommandName);
            CommandManager.RemoveHandler(CommandAlias);
            CommandManager.RemoveHandler(FluffyCommand);
        }
    }

    private unsafe void OnFrameworkUpdate(IFramework framework)
    {
        // FrameDeltaTime, not framework.UpdateDelta: UpdateDelta is wall-clock
        // truncated to whole ms, so summing it drifts. FrameDeltaTime is the
        // full-precision delta the game ticks its own animations with.
        var fw = CSFramework.Instance();
        if (fw == null) return;
        // First: the zone guard must run when Game.Tick is paused or throwing.
        try { Offline?.Tick(); }
        catch (Exception e) { if (OfflineProcessState.Tainted) OfflineSession.CloseGame($"offline guard update failed: {e.Message}"); DiagnosticLog.Warn($"[Plugin] Offline.Tick threw: {e}"); }
        Natives.Tick(fw->FrameDeltaTime);
        // Both ticks reach code driven by whatever a relay sent; neither may take the frame
        // pump down.
        try { Runs.Tick(); }
        catch (Exception e) { DiagnosticLog.Warn($"[Plugin] Runs.Tick threw: {e}"); }
        try { Game.Tick(fw->FrameDeltaTime); }
        catch (Exception e) { Game.CancelPause(); DiagnosticLog.Warn($"[Plugin] Game.Tick threw: {e}"); }
        Captures?.Tick();
#if DEBUG
        try { DamageDebugWindow.Instance?.Tick(fw->FrameDeltaTime); }
        catch (Exception e) { DiagnosticLog.Warn($"[Plugin] DamageDebugWindow.Tick threw: {e}"); }
#endif
        try
        {
            // Every frame, not just while the settings are drawn: peers read what the host has
            // selected whether or not its window is open.
            if (Multiplayer.SessionCode != null)
            {
                Multiplayer.PublishSelectedScenario(MainWindow.SelectedScenario);
                Multiplayer.PublishScenarioSettings(MainWindow.SelectedScenario);
            }
            Multiplayer.Tick(fw->FrameDeltaTime);
        }
        catch (Exception e) { DiagnosticLog.Warn($"[Plugin] Multiplayer.Tick threw: {e}"); }

    }

    private void StartOffline()
    {
        try
        {
            Offline = new Offline.OfflineSession();
            windowSystem.AddWindow(Offline.ConfigWindow);
            var icon = TextureProvider.GetFromManifestResource(typeof(Plugin).Assembly, "AnoMech.OfflineIcon.png");
            offlineTitleEntry = TitleScreenMenu.AddEntry("FluffySim offline mode", icon, Offline.OpenFromTitle);
        }
        catch (Exception e) { Log.Warning($"[Plugin] Offline mode is unavailable: {e.Message}"); }
    }

    private void OnTerritoryChanged(uint territory)
    {
        ZoneControl.NoteTerritoryChanged(territory);
        Postmortem.Refresh(territory);
        var row = DataManager.GetExcelSheet<TerritoryType>()?.GetRowOrDefault(territory);
        var isInn = row?.TerritoryIntendedUse.RowId == 2; // TerritoryIntendedUse.Inn
        if (!isInn)
        {
            var name = row?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
            LogManager.LogEnterInstance(territory, name);
        }

        if (!isInn)
        {
            MainWindow.IsOpen = false;
            return;
        }
        if (Config.OpenSimMenuOnInn)
            MainWindow.IsOpen = true;
    }

    private void OnLogout(int type, int code) => ZoneControl.NoteLogout(type, code);

    private void OnDutyStarted(IDutyStateEventArgs args)
        => LogManager.LogCombatStart(args.TerritoryType.RowId);

    private void OnDutyWiped(IDutyStateEventArgs args)
        => LogManager.LogCombatEnd(args.TerritoryType.RowId, wipe: true);

    private void OnDutyCompleted(IDutyStateEventArgs args)
        => LogManager.LogCombatEnd(args.TerritoryType.RowId, wipe: false);

    private void OnCommand(string command, string args)
    {
        var trimmed = args.Trim();
        if (trimmed.Equals("dump", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("dump ", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("record", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("record ", StringComparison.OrdinalIgnoreCase))
        {
            var isDump = trimmed.StartsWith("dump", StringComparison.OrdinalIgnoreCase);
            var rest = trimmed[(isDump ? 4 : 6)..].Trim();
            Framework.RunOnFrameworkThread(() =>
            {
                if (disposing || Captures == null) return;
                if (isDump) Captures.Dump(rest);
                else Captures.Record(rest);
            });
            return;
        }
        if (args.Trim().StartsWith("snapshot ", StringComparison.Ordinal))
        {
            var label = args.Trim()[9..];
            Framework.RunOnFrameworkThread(() =>
            {
                if (disposing) return;
                try { ChatGui.Print($"FluffySim arena snapshot saved: {ArenaSnapshot.Save(label)}"); }
                catch (Exception e) { ChatGui.Print($"FluffySim arena snapshot failed: {e.Message}"); }
            });
            return;
        }
        if (trimmed.StartsWith("wipe ", StringComparison.OrdinalIgnoreCase))
        {
            PostmortemWindow.OpenFile(trimmed[5..]);
            return;
        }
        if (trimmed.StartsWith("stats ", StringComparison.OrdinalIgnoreCase))
        {
            RaidRecord.Print(trimmed[6..]);
            return;
        }
        switch (args.Trim())
        {
            case "stats":
                RaidRecordWindow.Toggle();
                break;
            case "wipe":
                PostmortemWindow.Toggle();
                break;
            case "firewall":
                ChatGui.Print($"FluffySim firewall: {Natives.Zone.FirewallStatus}");
                break;
            case "antikb":
                Framework.RunOnFrameworkThread(() =>
                {
                    if (disposing) return;
                    var activated = Windows.PracticeAntiKnockbackControls.Press(Game.ActiveScenario,
                        Game.Player is { Dead: false }, Game.World.PracticeAntiKnockback);
                    ChatGui.Print(activated ? "FluffySim: local anti-knockback active for 6 seconds." : "FluffySim: local anti-knockback unavailable (Meteors only, once per run, not while paused or KO).");
                });
                break;
            case "offline":
                Offline?.ConfigWindow.Toggle();
                break;
            case "config":
                ConfigWindow.Toggle();
                break;
            case "mp":
            case "multiplayer":
                MainWindow.OpenMultiplayer();
                break;
            case "start":
                Runs.Start(MainWindow.Selection, solo: false);
                break;
            case "start solo":
                Runs.Start(MainWindow.Selection, solo: true);
                break;
            case "reset":
                Runs.Reset();
                break;
            case "leave":
                Runs.Leave();
                break;
            default:
                MainWindow.Toggle();
                break;
        }
    }

    public void ToggleConfigUi() => ConfigWindow.Toggle();
    public void ToggleMainUi() => MainWindow.Toggle();

    public void OpenSettings()
    {
        ConfigWindow.IsOpen = true;
        ConfigWindow.BringToFront();
    }
}
