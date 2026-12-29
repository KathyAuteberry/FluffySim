using AnoMech.Core.Native.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using AnoMech.Core.Map;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using SessionStatus = AnoMech.Core.Game.SessionStatus;
using PracticeLoop = AnoMech.Core.Game.PracticeLoop;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using static AnoMech.Core.Game.Game;
using AnoMech.Core.Native.Implementations;

namespace AnoMech.Windows;

public unsafe class MainWindow : Window, IDisposable
{
    private const float ScenarioButtonExtraPadding = 6f;
    private const float SetupDropdownWidth = 180f;

    internal static readonly Vector4 StartColor = new(0.18f, 0.40f, 0.24f, 0.92f);
    internal static readonly Vector4 StopColor = new(0.45f, 0.14f, 0.16f, 0.92f);
    private static readonly Vector4 RunningColor = new(0.35f, 0.85f, 0.45f, 1f);
    private static readonly Vector4 PausedColor = new(1f, 0.65f, 0.25f, 1f);
    private static readonly Vector4 MistakeColor = new(1f, 0.65f, 0.25f, 1f);
    private static readonly Vector4 FailedColor = new(1f, 0.38f, 0.35f, 1f);
    // Fixed rather than theme-derived: Dalamud's default ButtonActive is red, which reads as
    // "stop"/error next to the semantic Start/Stop buttons.
    private static readonly Vector4 SelectionColor = new(0.30f, 0.55f, 0.85f, 1f);
    private static readonly Vector4 SelectionHoveredColor = new(0.28f, 0.50f, 0.78f, 0.92f);
    private static readonly Vector4 SelectionActiveColor = new(0.22f, 0.42f, 0.68f, 1f);
    private static readonly Vector4 HoverColor = new(0.24f, 0.39f, 0.60f, 0.88f);

    private readonly Plugin plugin;
    private readonly TitleBarButton autoCollapseButton;
    private ScenarioSidebarDuty? _openDuty;
    internal ScenarioPanelWindow ScenarioPanel { get; }
    internal PartyPanelWindow PartyPanel { get; }
    internal ChatWindow Chat { get; }
    private readonly MultiplayerUi multiplayerUi;
    internal Vector2 ScenarioPanelAnchor { get; private set; }
    internal Vector2 RightPanelAnchor { get; private set; }
    internal float ScenarioPanelHeight { get; private set; }
    internal bool IsActuallyCollapsed { get; private set; }
    internal IScenario? SelectedScenario => _selectedScenario;
    private IScenario? _selectedScenario;

    internal ScenarioSelection? Selection => _selectedScenario is { } scenario
        ? new ScenarioSelection(scenario, HasStartableStrat() ? _selectedStrat : null, _selectedWaymark, SelectedSeed, _roleOverride,
            _spectator ? _roleOverride ?? PartyPresets.SkipRoleForJob(Natives.BattleCharas.LocalPlayer.ClassJob) : null,
            _learn && !_spectator && scenario.SupportsLearnMode)
        : null;

    private PartyRole? _roleOverride;
    internal PartyRole? SelectedRoleOverride => _roleOverride;
    private bool _soloMode;
    private bool _spectator;
    private bool _learn;
    private static readonly string[] PovLabels = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    // Index into the selected scenario's AiStrats; reset to the first strat whenever the
    // selected scenario changes. -1 when a grouped scenario's selected region has no strats
    // (Start is then gated off).
    private int _selectedStrat;

    // Index into the selected zone's WaymarkPresets. Remembered per zone so switching between
    // scenarios in the same encounter keeps the chosen layout.
    private int _selectedWaymark;
    private readonly Dictionary<IZone, int> _waymarkMemory = new();

    // Seed for the next Start: empty rolls a fresh one each time, a number replays it every time.
    internal int? SelectedSeed => int.TryParse(_seedText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed) ? seed : null;
    private string _seedText = "";


    // The region/group label currently selected in the strat picker, for scenarios that
    // declare StratGroups. Null until a grouped scenario is drawn (then it snaps to the
    // first group); stays null for ungrouped scenarios. Filters AiStrats under the buttons.
    private string? _selectedStratGroup;

    // The last region picked per grouped scenario, restored on a switch back to it.
    private readonly Dictionary<IScenario, string> _stratGroupMemory = new();

    // Index 0 = Auto (null override); indices 1..8 map to (PartyRole)(idx - 1).
    // Labels are the canonical raid role abbreviations: MT/OT tanks, H1/H2 healers
    // (H1 = regen), M1/M2 melee DPS, R1/R2 ranged DPS (R1 = phys).
    private static readonly string[] RoleLabels =
        ["Auto", "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

#if DEBUG
    private readonly DebugMenu debugMenu;
#endif

    // The ### id keeps the window identity "MainWindow" across versions and builds.
    private static readonly string TitleText = TitleWithVersion();

    private static string TitleWithVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var v = assembly.GetName().Version;
        var version = v is null ? "" : $" v{v.Major}.{v.Minor}.{v.Build}.{v.Revision}";
        var build = assembly.ManifestModule.ModuleVersionId.ToString("N")[..8];
        return $"FluffySim{version} · {build}";
    }

    // The title bar still shows while the window is collapsed for the run.
    private static string Title(bool failed) => $"{TitleText}{(failed ? " — Failed" : "")}###MainWindow";

    public MainWindow(Plugin plugin)
        : base(Title(failed: false))
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        Flags |= ImGuiWindowFlags.NoResize;

        this.plugin = plugin;
        ScenarioPanel = new ScenarioPanelWindow(this);
        PartyPanel = new PartyPanelWindow(this, Plugin.Multiplayer);
        Chat = new ChatWindow(Plugin.Multiplayer);
        multiplayerUi = new MultiplayerUi(plugin);
        IsOpen = false;
        RestoreSelectedScenario();

        autoCollapseButton = new TitleBarButton
        {
            Icon = FontAwesomeIcon.CompressAlt,
            IconOffset = new Vector2(1f, 1f),
            Priority = 2,
            Click = _ =>
            {
                Plugin.Config.AutoCollapseWhileRunning = !Plugin.Config.AutoCollapseWhileRunning;
                Plugin.Config.Save();
            },
            ShowTooltip = () => ImGui.SetTooltip(
                $"Auto-collapse while running: {(Plugin.Config.AutoCollapseWhileRunning ? "On" : "Off")}"),
        };
        TitleBarButtons.Add(autoCollapseButton);

        // Small gear opens the settings window (same toggle as /anomech config).
        TitleBarButtons.Add(new TitleBarButton
        {
            Icon = FontAwesomeIcon.Cog,
            IconOffset = new Vector2(2f, 1f) * uiScale,
            Priority = 0,
            Click = _ => plugin.ToggleConfigUi(),
            ShowTooltip = () => ImGui.SetTooltip("Settings"),
        });
#if DEBUG
        debugMenu = new DebugMenu(plugin);
#endif
    }

    public void Dispose()
    {
#if DEBUG
        debugMenu.Dispose();
#endif
    }

    private readonly StartClickGuard startClicks = new();
    private bool _wasPracticeVisible;
    private bool _wasInInstance;
    private bool _wasScenarioActive;
    private SessionStatus _lastStatus;
    private ScenarioSession? _lastRun;
    private bool _clearCollapsedRequest;

    // In a session the run counts from the start handshake, before Game has one.
    private bool RunActive => Plugin.Multiplayer.SessionCode != null ? Plugin.Multiplayer.IsRunning : Plugin.Game.Status >= SessionStatus.Running;

    private bool InSession => Plugin.Multiplayer.InSession;
    private bool IsGuest => Plugin.Multiplayer.SessionCode != null && !Plugin.Multiplayer.IsHost;

    // The whole window becomes the multiplayer setup screen until a session starts.
    private bool _showMultiplayerSetup;
    internal bool ShowingMultiplayerSetup => _showMultiplayerSetup && !InSession;
    private bool _wasInSession;

    internal void OpenMultiplayer()
    {
        IsOpen = true;
        if (!InSession) _showMultiplayerSetup = true;
    }

    // A session that ended on someone else's terms reopens the setup screen, where its reason
    // is shown; leaving on our own returns to the scenario view.
    private void TrackSessionEnd()
    {
        var inSession = InSession;
        if (inSession) _showMultiplayerSetup = false;
        else if (_wasInSession && Plugin.Multiplayer.SessionEndReason != null) _showMultiplayerSetup = true;
        _wasInSession = inSession;
    }

    // A guest runs whatever the host picked, so its window shows that scenario.
    private void FollowHostScenario()
    {
        if (!IsGuest || Plugin.Multiplayer.TryResolveScenario() is not { } hostScenario) return;
        if (_selectedScenario != hostScenario) SelectScenario(hostScenario, persist: false);
    }

    // The window is collapsible while a scenario runs, and expands again when the run ends.
    // Outside a run, fake-zone sessions keep it expanded so the next action is visible.
    public override void PreOpenCheck()
    {
        TrackSessionEnd();
        FollowHostScenario();
        if (_clearCollapsedRequest)
        {
            Collapsed = null;
            CollapsedCondition = ImGuiCond.None;
            _clearCollapsedRequest = false;
        }

        var practiceControls = CurrentPracticeControls();
        var antiKnockback = PracticeAntiKnockbackControls.Evaluate(Plugin.Game.ActiveScenario,
            Plugin.Game.World.Party.Player?.IsAlive() == true, Plugin.Game.World.PracticeAntiKnockback);
        var practiceVisible = !Natives.Zone.NativePracticeReady && (practiceControls.Visible || antiKnockback.Visible);
        if (practiceVisible && !_wasPracticeVisible) RequestCollapsed(false);
        _wasPracticeVisible = practiceVisible;
        var scenarioActive = RunActive;
        var status = Plugin.Game.Status;
        WindowName = Title(Plugin.Game.LastRun is { } lastRun && IsFailed(lastRun.Status));
        // A Restart replaces the run without the window ever seeing it inactive.
        var currentRun = Plugin.Game.LastRun;
        var runReplaced = currentRun != null && _lastRun != null && currentRun != _lastRun;
        _lastRun = currentRun;
        if (scenarioActive && (!_wasScenarioActive || runReplaced))
        {
            if (Plugin.Config.AutoCollapseWhileRunning && !practiceVisible)
                RequestCollapsed(true);
        }
        // Not on a failure the run plays on from: expanding mid-fight gets in the way.
        if (status >= SessionStatus.Frozen && status != _lastStatus)
        {
            RequestCollapsed(false);
        }
        else if (!scenarioActive && _wasScenarioActive)
        {
            RequestCollapsed(false);
        }

        var inInstance = Plugin.Game.World.Map.IsInInstance;
        if (inInstance)
        {
            IsOpen = true;
            ShowCloseButton = false;
            RespectCloseHotkey = false;
            if (scenarioActive && !practiceVisible)
                Flags &= ~ImGuiWindowFlags.NoCollapse;
            else
                Flags |= ImGuiWindowFlags.NoCollapse;
            if (!_wasInInstance)
            {
                ScenarioPanel.Close();
                if (!scenarioActive)
                    RequestCollapsed(false);
            }
        }
        else
        {
            ShowCloseButton = true;
            RespectCloseHotkey = true;
            Flags &= ~ImGuiWindowFlags.NoCollapse;
            if (_wasInInstance)
                CollapsedCondition = ImGuiCond.FirstUseEver;
        }

        _wasScenarioActive = scenarioActive;
        _lastStatus = status;
        _wasInInstance = inInstance;
    }

    private void RequestCollapsed(bool collapsed)
    {
        Collapsed = collapsed;
        CollapsedCondition = ImGuiCond.Always;
        _clearCollapsedRequest = true;
    }

    public override void PreDraw()
    {
        autoCollapseButton.IconColor = Plugin.Config.AutoCollapseWhileRunning
            ? StyleColor(ImGuiCol.Text)
            : StyleColor(ImGuiCol.TextDisabled);

        ImGui.SetNextWindowSize(MainWindowSize(), ImGuiCond.Always);
    }

    // A fixed portrait golden rectangle, wide enough for the run-mode buttons with room to spare,
    // so the scenario list beside the window, which takes the window's height, stays usable.
    // Content that does not fit scrolls.
    private const float MinimumWidth = 380f;
    private const float RunModeBreathingRoom = 1.15f;

    private static Vector2 MainWindowSize()
    {
        var style = ImGui.GetStyle();
        var width = MathF.Max(
            MinimumWidth * ImGuiHelpers.GlobalScale,
            SegmentWidths(RunModes).Sum() * RunModeBreathingRoom + style.WindowPadding.X * 2f + style.ScrollbarSize);
        return new Vector2(width, width * 1.618034f);
    }

    public override void PostDraw()
    {
        var window = ImGuiP.FindWindowByName(WindowName);
        IsActuallyCollapsed = !window.IsNull && window.Collapsed;
        if (IsActuallyCollapsed && _selectedScenario != null)
            DrawCollapsedTitleStatus(window);
    }

    // Dalamud draws two buttons of its own in every title bar, beside ours.
    private const int DalamudTitleBarButtons = 2;

    // Collapsed, the window shows only its title bar, so the run status moves there, right-aligned
    // short of the title bar buttons.
    private void DrawCollapsedTitleStatus(ImGuiWindowPtr window)
    {
        var style = ImGui.GetStyle();
        var height = ImGui.GetFrameHeight();
        var buttonCount = TitleBarButtons.Count + DalamudTitleBarButtons + (ShowCloseButton ? 1 : 0);
        var buttonsWidth = buttonCount * (ImGui.GetFontSize() + style.ItemInnerSpacing.X + style.FramePadding.X);
        var right = window.Pos.X + window.Size.X - style.FramePadding.X - buttonsWidth - 10f * ImGuiHelpers.GlobalScale;
        var titleEnd = window.Pos.X + style.FramePadding.X + ImGui.GetFontSize() + style.ItemInnerSpacing.X
            + ImGui.CalcTextSize(WindowName[..WindowName.IndexOf("###", StringComparison.Ordinal)]).X
            + 12f * ImGuiHelpers.GlobalScale;
        var (label, color) = RunStatus(Plugin.Game);
        var drawList = window.DrawList;
        drawList.PushClipRect(window.Pos, window.Pos + new Vector2(window.Size.X, height));
        DrawStatusOverlay(label, color, right, titleEnd, window.Pos.Y, height, drawList,
            Plugin.Game.LastRun is { Issues.Count: > 0 } run ? run.Issues : null, hoverChecked: false);
        drawList.PopClipRect();
    }

    public override void Draw()
    {
        plugin.Offline?.DrawMainWindowBar();
        var windowPos = ImGui.GetWindowPos();
        var contentTop = windowPos.Y + ImGui.GetFrameHeight();
        ScenarioPanelAnchor = new Vector2(windowPos.X, contentTop);
        ScenarioPanelHeight = windowPos.Y + ImGui.GetWindowSize().Y - contentTop;
        RightPanelAnchor = new Vector2(windowPos.X + ImGui.GetWindowSize().X, contentTop);
        var uiScale = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4f * uiScale);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 4f * uiScale);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 4f * uiScale);
        if (ShowingMultiplayerSetup)
            multiplayerUi.DrawSetupScreen(() => _showMultiplayerSetup = false);
        else
            DrawMainContent();
        ImGui.PopStyleVar(3);
    }

    // Size the left panel to the widest scenario label so names never clip as scenarios are added.
    internal float ScenarioPanelWindowWidth()
    {
        var style = ImGui.GetStyle();
        var widest = 0f;
        foreach (var section in Plugin.Game.Catalog.SidebarSections)
        {
            widest = Math.Max(widest, ImGui.CalcTextSize(section.Title).X);
            foreach (var duty in section.Duties)
                widest = Math.Max(widest, ImGui.CalcTextSize(duty.Title).X + style.IndentSpacing);
        }
        foreach (var zone in Plugin.Game.Catalog.Zones)
        {
            foreach (var phase in Plugin.Game.Catalog.PhasesOf(zone))
                foreach (var scenario in Plugin.Game.Catalog.ScenariosOf(phase))
                    widest = Math.Max(widest, ImGui.CalcTextSize(scenario.DisplayName()).X + style.IndentSpacing);
        }
        var measured = widest
            + style.FramePadding.X * 2
            + style.CellPadding.X * 2
            + style.ScrollbarSize
            + ScenarioButtonExtraPadding * 2 * ImGuiHelpers.GlobalScale;
        var contentWidth = Math.Max(180f * ImGuiHelpers.GlobalScale, measured);
        return contentWidth + style.WindowPadding.X * 2;
    }

    internal void DrawScenariosPanel()
    {
        // Switching scenarios inside a loaded zone skips the zone reload, so another zone's
        // scenario would run on the wrong territory.
        var lockedZone = Plugin.Game.World.Map.IsInInstance ? _selectedScenario?.Phase.Zone : null;
        ImGui.TextUnformatted(lockedZone?.Name ?? "Scenarios");
        ImGui.Separator();

        if (lockedZone != null)
        {
            var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
            DrawZoneScenarios(lockedZone, right);
            return;
        }
        foreach (var section in Plugin.Game.Catalog.SidebarSections)
        {
            if (section.Duties.Count == 0) continue;
            ImGui.Spacing();
            ImGui.TextUnformatted(section.Title);
            ImGui.Separator();
            foreach (var duty in section.Duties)
                DrawDutySection(section, duty);
        }
    }

    private void DrawDutySection(ScenarioSidebarSection section, ScenarioSidebarDuty duty)
    {
        var shouldOpen = _openDuty == duty;
        ImGui.SetNextItemOpen(shouldOpen, ImGuiCond.Always);
        var containsSelection = duty.Zones.Any(zone => ZoneContains(zone, _selectedScenario));
        var headerColor = BlendColor(
            StyleColor(ImGuiCol.WindowBg),
            StyleColor(ImGuiCol.Header),
            0.72f);
        ImGui.PushStyleColor(ImGuiCol.Header,
            containsSelection ? BlendColor(headerColor, SelectionColor, 0.58f) : headerColor);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, containsSelection ? SelectionHoveredColor : HoverColor);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, SelectionActiveColor);
        var open = ImGui.CollapsingHeader($"{duty.Title}###scenario-duty-{section.Title}-{duty.Title}");
        ImGui.PopStyleColor(3);
        if (containsSelection) DrawSelectionAccent();
        var sectionRight = ImGui.GetItemRectMax().X;
        if (open != shouldOpen) _openDuty = open ? duty : null;
        if (!open) return;
        ImGui.Indent();
        foreach (var zone in duty.Zones)
            DrawZoneScenarios(zone, sectionRight);
        ImGui.Unindent();
    }

    private void DrawZoneScenarios(IZone zone, float sectionRight)
    {
        var inSession = InSession;
        var guest = IsGuest;
        var buttonPadding = ImGui.GetStyle().FramePadding;
        buttonPadding.X += ScenarioButtonExtraPadding * ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, buttonPadding);
        ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign, new Vector2(0f, 0.5f));
        foreach (var phase in Plugin.Game.Catalog.PhasesOf(zone))
            foreach (var scenario in Plugin.Game.Catalog.ScenariosOf(phase))
            {
                var selected = _selectedScenario == scenario;
                var refusal = !inSession ? null
                    : guest ? "The host picks the scenario."
                    : !scenario.SupportsMultiplayer ? "This scenario doesn't support multiplayer."
                    : Plugin.Multiplayer.UnplayableReason(scenario);
                if (selected) PushSelectedScenarioStyle();
                else PushScenarioHoverStyle();
                // Zone-qualified: two zones can hold same-named scenarios (UMAD and UCOB
                // both have a P5 "Exaflares"), and a shared ImGui id makes the second
                // button unclickable.
                ImGui.PushID(scenario.FullName());
                var buttonWidth = sectionRight - ImGui.GetCursorScreenPos().X;
                ImGui.BeginDisabled(refusal != null);
                var clicked = ImGui.Button(scenario.DisplayName(), new Vector2(buttonWidth, 0));
                ImGui.EndDisabled();
                if (refusal != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    ImGui.SetTooltip(refusal);
                if (selected)
                {
                    DrawSelectionAccent();
                    ImGui.PopStyleColor(3);
                }
                else
                {
                    ImGui.PopStyleColor(2);
                }
                ImGui.PopID();
                if (clicked) SelectScenario(scenario);
            }
        ImGui.PopStyleVar(2);
    }

    private void RestoreSelectedScenario()
    {
        var catalog = Plugin.Game.Catalog;
        var saved = catalog.Scenarios.FirstOrDefault(scenario =>
            string.Equals(scenario.FullName(), Plugin.Config.LastSelectedScenario, StringComparison.Ordinal));
        var first = catalog.SidebarSections.SelectMany(section => section.Duties)
            .SelectMany(duty => duty.Zones)
            .SelectMany(catalog.PhasesOf)
            .SelectMany(catalog.ScenariosOf)
            .FirstOrDefault();
        if ((saved ?? first) is { } scenario) SelectScenario(scenario, persist: false);
    }

    // Select a scenario and reset its per-scenario UI state (strat, waymark, remembered region).
    private void SelectScenario(IScenario scenario, bool persist = true)
    {
        if (_selectedScenario is { } previousScenario)
            _waymarkMemory[previousScenario.Phase.Zone] = _selectedWaymark;

        _selectedScenario = scenario;
        _openDuty = Plugin.Game.Catalog.SidebarSections.SelectMany(section => section.Duties)
            .FirstOrDefault(duty => duty.Zones.Contains(scenario.Phase.Zone));
        _soloMode = false;
        _selectedStrat = 0;
        _selectedWaymark = _waymarkMemory.GetValueOrDefault(scenario.Phase.Zone);
        if (_selectedWaymark < 0 || _selectedWaymark >= scenario.Phase.Zone.WaymarkPresets.Count)
            _selectedWaymark = 0;
        // Persisted strategy identity takes precedence over transient region memory.
        _selectedStratGroup = _stratGroupMemory.GetValueOrDefault(scenario);
        if (Plugin.Config.ScenarioStrategies.TryGetValue(scenario.FullName(), out var savedStrategy))
        {
            for (var i = 0; i < scenario.AiStrats.Count; i++)
                if (StrategyKey(scenario.AiStrats[i]) == savedStrategy)
                {
                    _selectedStrat = i;
                    _selectedStratGroup = scenario.AiStrats[i].Region;
                    break;
                }
        }
        ReconcileStrat();

        if (persist)
        {
            Plugin.Config.LastSelectedScenario = scenario.FullName();
            Plugin.Config.Save();
        }
    }

    // Null when a scenario may be picked from another window right now.
    internal string? PractiseBlockedReason()
    {
        var c = Plugin.Condition;
        if (InSession) return "You are in a multiplayer session.";
        if (RunActive) return "A scenario is running. Stop it first.";
        // Another zone's scenario would run in the arena that is still loaded.
        if (Plugin.Game.World.Map.IsInInstance) return "You are still in an arena. Leave it first.";
        if (c[ConditionFlag.BoundByDuty] || c[ConditionFlag.BoundByDuty56] || c[ConditionFlag.BoundByDuty95]) return "You are in a duty.";
        return null;
    }

    // Only opens the window and picks: starting stays with the player and everything that guards it.
    internal void Practise(IScenario scenario, string? strategyGroup, PartyRole? role)
    {
        if (PractiseBlockedReason() != null) return;
        SelectScenario(scenario);
        if (StrategyFor(scenario.AiStrats, _selectedStrat, strategyGroup) is var strat && strat != _selectedStrat)
        {
            _selectedStrat = strat;
            _selectedStratGroup = scenario.AiStrats[strat].Region;
            ReconcileStrat();
        }
        if (role != null) _roleOverride = role;
        _showMultiplayerSetup = false;
        IsOpen = true;
        RequestCollapsed(false);
        BringToFront();
    }

    // Keeps the player's own pick when it is of that group already.
    internal static int StrategyFor(IReadOnlyList<IScenarioAi> strats, int picked, string? group)
    {
        if (group == null || (picked >= 0 && picked < strats.Count && strats[picked].Group == group)) return picked;
        for (var i = 0; i < strats.Count; i++)
            if (strats[i].Group == group) return i;
        return picked;
    }

    private static string StrategyKey(IScenarioAi ai) => Postmortem.Live.SelectedStrategies.Key(ai);

    private void SaveStrategy()
    {
        if (_selectedScenario is not { } scenario || _selectedStrat < 0 || _selectedStrat >= scenario.AiStrats.Count) return;
        Plugin.Config.ScenarioStrategies[scenario.FullName()] = StrategyKey(scenario.AiStrats[_selectedStrat]);
        Plugin.Config.Save();
    }

    private const string MpDisabledReason = "Disabled in a multiplayer session.";

    // Empty means the scenario has no region selector.
    private static IReadOnlyList<string> StratGroups(IScenario scenario)
    {
        var groups = new List<string>();
        foreach (var ai in scenario.AiStrats)
            if (ai.Region is { } g && !groups.Contains(g)) groups.Add(g);
        groups.Sort((a, b) => a == b ? 0 : a == "JP" ? -1 : b == "JP" ? 1 : string.CompareOrdinal(a, b));
        return groups;
    }

    private void DrawMainContent()
    {
        var inSession = InSession;
        if (_selectedScenario == null)
        {
            DrawScenarioPanelToggle();
            ImGui.SameLine();
            ImGui.TextDisabled("Select a scenario");
            if (inSession) DrawSession();
            else DrawMultiplayerButton();
            return;
        }

        var game = Plugin.Game;
        var mpGuest = IsGuest;
        ReconcileSetup(inSession, mpGuest);
#if DEBUG
        if (inSession) game.EventTimeScale = 1f;
#endif

        DrawScenarioHeader(game);
        if (inSession) DrawSession();
        DrawSpectatorMode(game);
        DrawPrimaryActions(game, inSession);
        if (!inSession) DrawSoloOption(game);
        DrawLocationHint();
        DrawRunOptions(game, Plugin.Practice, inSession);

        ImGui.Spacing();
        DrawSections(_selectedScenario, inSession, mpGuest);
    }

    // Every frame, Setup expanded or not: both Start buttons read these.
    // In a session the role comes from the Party panel seat, and only the host's region/strat
    // is broadcast and run; each is reset, not just disabled, so a stale pick can't apply.
    private void ReconcileSetup(bool mpConnected, bool mpGuest)
    {
        if (mpConnected)
        {
            _roleOverride = null;
            _spectator = false;
            _learn = false;
        }
        if (mpGuest)
        {
            _selectedStrat = 0;
            _selectedStratGroup = null;
        }
        ReconcileStrat();
        if (!mpGuest) FollowStrategyWaymarks();
    }

    // The strat whose WaymarkPreset was last applied. Re-applied only when the strat changes, so a
    // layout picked by hand in the dropdown stays until the next strat or scenario switch.
    private IScenarioAi? _waymarksFollowStrat;

    private void FollowStrategyWaymarks()
    {
        if (_selectedScenario is not { } scenario || _selectedStrat < 0 || _selectedStrat >= scenario.AiStrats.Count) return;
        var strat = scenario.AiStrats[_selectedStrat];
        if (ReferenceEquals(strat, _waymarksFollowStrat)) return;
        _waymarksFollowStrat = strat;
        var presets = scenario.Phase.Zone.WaymarkPresets;
        var preferred = presets.ToList().FindIndex(preset => preset.Name == strat.WaymarkPreset);
        if (preferred < 0 || preferred == _selectedWaymark) return;
        _selectedWaymark = preferred;
        _waymarkMemory[scenario.Phase.Zone] = preferred;
        if (Plugin.Game.World.Map.IsInInstance)
            Plugin.Game.World.PlaceWaymarks(presets[preferred].Markers);
    }

    private void DrawSeedControl()
    {
        ImGui.SetNextItemWidth(120f * ImGuiHelpers.GlobalScale);
        ImGui.InputTextWithHint("Seed##run-seed", "random", ref _seedText, 16, ImGuiInputTextFlags.CharsDecimal);
        if (_seedText.Length > 0)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton("Clear##run-seed")) _seedText = "";
        }

        // The world keeps its last run's Rng until the next start reseeds it.
        var lastText = Plugin.Game.World.Rng.Seed.ToString(CultureInfo.InvariantCulture);
        ImGui.TextUnformatted($"Last seed: {lastText}");
        ImGui.SameLine();
        if (ImGui.SmallButton("Reuse##last-seed")) _seedText = lastText;
        ImGui.SameLine();
        if (ImGui.SmallButton("Copy##last-seed")) ImGui.SetClipboardText(lastText);
        ImGui.Separator();
    }

#if DEBUG
    // In a session MultiplayerManager owns DebugBotControl.Enabled per run, so route through its
    // sticky toggle (as the Party panel does); solo nothing else writes the flag.
    private void DrawBotControlsPlayer(bool inSession)
    {
        var mp = Plugin.Multiplayer;
        if (inSession)
        {
            var botControlled = mp.DebugBotControlled;
            ImGui.BeginDisabled(mp.Session.Started);
            if (ImGui.Checkbox("Bot controls player##bot-controls-player", ref botControlled))
                mp.SetDebugBotControlled(botControlled);
            ImGui.EndDisabled();
        }
        else
        {
            var enabled = DebugBotControl.Enabled;
            if (ImGui.Checkbox("Bot controls player##bot-controls-player", ref enabled))
                DebugBotControl.Enabled = enabled;
        }
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(inSession
                ? "Your seat is driven by the strat's AI. Locked once the fight starts."
                : "Your character is driven by the strat's AI, like a bot in your role.");
        ImGui.Separator();
    }
#endif

    // _selectedStrat stays an absolute index into AiStrats (what RunScenario consumes): for a
    // grouped scenario, a strat of the selected region (its first when the pick isn't in it, -1
    // when it has none); otherwise in range.
    private void ReconcileStrat()
    {
        if (_selectedScenario is not { } scenario) return;
        var strats = scenario.AiStrats;
        var groups = StratGroups(scenario);
        if (groups.Count == 0)
        {
            if (strats.Count > 1) _selectedStrat = Math.Clamp(_selectedStrat, 0, strats.Count - 1);
            return;
        }
        if (!GroupsContain(groups, _selectedStratGroup)) _selectedStratGroup = groups[0];
        var inRegion = RegionStrats(strats);
        if (inRegion.Count == 0) _selectedStrat = -1;
        else if (!inRegion.Contains(_selectedStrat)) _selectedStrat = inRegion[0];
    }

    private List<int> RegionStrats(IReadOnlyList<IScenarioAi> strats)
    {
        var inRegion = new List<int>();
        for (var i = 0; i < strats.Count; i++)
            if (strats[i].Region == _selectedStratGroup) inRegion.Add(i);
        return inRegion.OrderBy(i => strats[i].Group == "Mana" ? 0 : 1).ThenBy(i => i).ToList();
    }

    // Mirrors the visibility rules of DrawStratSelector and DrawWaymarkSelector.
    private static bool HasStratChoice(IScenario scenario) =>
        StratGroups(scenario).Count > 0 || scenario.AiStrats.Count > 1;

    private static bool HasWaymarkChoice(IScenario scenario) =>
        scenario.Phase.Zone.WaymarkPresets.Count > 1;

    private void DrawSections(IScenario scenario, bool inSession, bool mpGuest)
    {
        // In a session the seat comes from the Party panel, so Setup can be left with nothing.
        var hasSetup = !inSession || HasStratChoice(scenario) || HasWaymarkChoice(scenario);
        if (hasSetup)
        {
            if (ImGui.TreeNodeEx("Setup###scenario-setup-v3",
                    ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.FramePadding))
            {
                if (SettingsGrid.Begin("##scenario-setup-grid"))
                {
                    if (!inSession) DrawRoleSelector();
                    DrawStratSelector(mpGuest);
                    DrawWaymarkSelector();
                    SettingsGrid.End();
                }
                ImGui.TreePop();
            }
            ImGui.Spacing();
        }

        if (ImGui.TreeNodeEx("Scenario settings###scenario-config-v3",
                ImGuiTreeNodeFlags.FramePadding))
        {
            if (inSession)
                multiplayerUi.DrawScenarioSettings(scenario);
            else
            {
                scenario.DrawSettings();
                scenario.DrawMultiplayerSettings();
            }
            ImGui.TreePop();
        }

        if (ImGui.TreeNodeEx("Advanced / RNG Seed###seed-v3", ImGuiTreeNodeFlags.FramePadding))
        {
            DrawSeedControl();
            ImGui.TreePop();
        }
#if DEBUG
        ImGui.Spacing();
        if (ImGui.TreeNodeEx("Debug###debug-v3",
                ImGuiTreeNodeFlags.FramePadding))
        {
            DrawBotControlsPlayer(inSession);
            ImGui.BeginDisabled(inSession);
            ImGui.BeginGroup();
            debugMenu.DrawSpeedControl();
            ImGui.EndGroup();
            ImGui.EndDisabled();
            if (inSession && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip(MpDisabledReason);
            debugMenu.DrawDebugContent();
            ImGui.TreePop();
        }
#endif
    }

    private void DrawScenarioHeader(AnoMech.Core.Game.Game game)
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        var contentStart = ImGui.GetCursorScreenPos();
        var contentWidth = ImGui.GetContentRegionAvail().X;
        var rowHeight = ImGui.GetFrameHeight();
        var scenario = _selectedScenario!;

        var (statusLabel, statusColor) = RunStatus(game);

        DrawScenarioPanelToggle();
        ImGui.SameLine();
        var statusGap = 12f * uiScale;
        var titleWidth = MathF.Max(0f,
            contentStart.X + contentWidth - statusGap - StatusOverlayWidth() - ImGui.GetCursorScreenPos().X);
        var titleStart = ImGui.GetCursorScreenPos().X;
        var drawnTitleWidth = DrawScenarioTitle(
            $"{scenario.Phase.Zone.DisplayName} —", scenario.DisplayName(), titleWidth, rowHeight);

        var minimumStatusX = titleStart + drawnTitleWidth + statusGap;
        DrawStatusOverlay(
            statusLabel,
            statusColor,
            contentStart.X + contentWidth,
            minimumStatusX,
            contentStart.Y,
            rowHeight,
            game.LastRun is { Issues.Count: > 0 } run ? run.Issues : null);

        var dividerColor = StyleColor(ImGuiCol.TextDisabled);
        dividerColor.W *= 0.35f;
        var dividerY = contentStart.Y + rowHeight;
        ImGui.GetWindowDrawList().AddLine(
            new Vector2(ImGui.GetWindowPos().X, dividerY),
            new Vector2(ImGui.GetWindowPos().X + ImGui.GetWindowSize().X, dividerY),
            ImGui.GetColorU32(dividerColor),
            1f * uiScale);
        ImGui.SetCursorScreenPos(new Vector2(
            contentStart.X,
            dividerY + ImGui.GetStyle().ItemSpacing.Y));
    }

    private void DrawScenarioPanelToggle()
    {
        if (DrawQuietIconButton(
                "scenario-panel-toggle",
                FontAwesomeIcon.Columns,
                active: ScenarioPanel.RequestedOpen))
            ScenarioPanel.ToggleRequested();
    }

    private static bool DrawQuietIconButton(string id, FontAwesomeIcon icon, bool active = false)
    {
        var button = StyleColor(ImGuiCol.Button);
        if (active)
        {
            var activeColor = StyleColor(ImGuiCol.ButtonActive);
            button = BlendColor(button, activeColor, 0.72f);
            button.W = MathF.Max(button.W, activeColor.W * 0.9f);
        }
        else
        {
            button.W *= 0.42f;
        }
        var hovered = StyleColor(ImGuiCol.ButtonHovered);
        if (active)
            hovered = BlendColor(hovered, StyleColor(ImGuiCol.ButtonActive), 0.55f);
        else
            hovered.W *= 0.78f;
        ImGui.PushStyleColor(ImGuiCol.Button, button);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hovered);
        if (active)
        {
            var border = AdjustColor(StyleColor(ImGuiCol.ButtonActive), 1.18f);
            border.W = 0.9f;
            ImGui.PushStyleColor(ImGuiCol.Border, border);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f * ImGuiHelpers.GlobalScale);
        }
        ImGui.PushStyleVar(
            ImGuiStyleVar.FramePadding,
            new Vector2(5f, 2f) * ImGuiHelpers.GlobalScale);
        var clicked = ImGuiComponents.IconButton(id, icon);
        ImGui.PopStyleVar(active ? 2 : 1);
        ImGui.PopStyleColor(active ? 3 : 2);
        return clicked;
    }

    private PracticeInvulnerabilityControls CurrentPracticeControls()
        => PracticeInvulnerabilityControls.Evaluate(Plugin.Game.ActiveScenario, Plugin.Game.World.Party.PlayerRole,
            Plugin.Game.World.Party.Player?.IsAlive() == true, Plugin.Game.World.PracticeInvulnerability);

    private void DrawPrimaryActions(AnoMech.Core.Game.Game game, bool inSession)
    {
        var practice = game.World.PracticeInvulnerability;
        var party = game.World.Party;
        var controls = CurrentPracticeControls();
        if (controls.Visible && !Natives.Zone.NativePracticeReady)
        {
            ImGui.TextUnformatted($"Practice Invulnerability: {controls.State}");
            ImGui.BeginDisabled(game.Paused || !controls.CanActivate);
            if (ImGui.Button("Practice Invulnerability (Local Only)"))
                PracticeInvulnerabilityControls.Press(game.ActiveScenario, party.PlayerRole, party.Player?.IsAlive() == true, practice);
            ImGui.EndDisabled();
        }
        var anti = game.World.PracticeAntiKnockback;
        var antiControls = PracticeAntiKnockbackControls.Evaluate(game.ActiveScenario, party.Player?.IsAlive() == true, anti);
        if (antiControls.Visible && !Natives.Zone.NativePracticeReady)
        {
            ImGui.TextUnformatted($"Practice Anti-Knockback: {antiControls.State}");
            ImGui.BeginDisabled(game.Paused || !antiControls.CanActivate);
            if (ImGui.Button("Practice Anti-Knockback (Local Only)"))
                PracticeAntiKnockbackControls.Press(game.ActiveScenario, party.Player?.IsAlive() == true, anti);
            ImGui.EndDisabled();
        }
        if (Natives.Zone.NativePracticeReady && (controls.Visible || antiControls.Visible))
        {
            ImGui.TextWrapped("Use your normal defensive hotbar ability. Its local cooldown resets on scenario start.");
            if (antiControls.Visible)
                ImGui.TextWrapped("Arm's Length / Surecast locked? Use /fluffysim antikb for a local six-second substitute (once per run).");
        }
        var uiScale = ImGuiHelpers.GlobalScale;
        var row = ScenarioRunControls.Evaluate(game, inSession, RunActive);
        var style = ImGui.GetStyle();
        var leaveLabel = inSession ? "Return to inn" : "Leave";
        // Room for the scrollbar whether it shows or not, so its coming and going moves nothing.
        var widths = ScenarioRunControls.Widths(
            ImGui.GetWindowWidth() - style.WindowPadding.X * 2f - style.ScrollbarSize, style.ItemSpacing.X, 140f * uiScale,
            ImGui.CalcTextSize(leaveLabel).X + style.FramePadding.X * 2f);
        var actionSize = new Vector2(widths.Button, 32f * uiScale);
        startClicks.Tick(ImGui.GetIO().DeltaTime);
        if (inSession) multiplayerUi.DrawStartButton(actionSize, Selection, row.StartEnabled, startClicks);
        else DrawStartButton(game, actionSize);
        if (row.Stop)
        {
            ImGui.SameLine();
            ImGui.BeginDisabled(!row.StopEnabled);
            if (DrawSemanticButton("Stop", actionSize, StopColor))
                plugin.Runs.Reset();
            ImGui.EndDisabled();
        }
        if (row.Leave)
        {
            ImGui.SameLine();
            ImGui.BeginDisabled(!row.LeaveEnabled);
            if (DrawSemanticButton($"{leaveLabel}###leave-instance", actionSize with { X = widths.Leave }, StopColor))
                plugin.Runs.Leave();
            ImGui.EndDisabled();
            if (inSession && ImGui.IsItemHovered())
                ImGui.SetTooltip("Takes the whole party back to the inn. Everyone stays in the session.");
        }
        if (row.Pause)
        {
            var pause = ScenarioPauseControls.Evaluate(game, inSession);
            ImGui.SameLine();
            ImGui.BeginDisabled(!pause.Enabled);
            if (DrawSemanticButton(pause.Label, actionSize, SelectionColor))
                ScenarioPauseControls.Press(game, inSession);
            ImGui.EndDisabled();
            if (inSession && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("Pause is available for local practice; multiplayer pause is not synchronized.");
        }
        if (!inSession && !RunActive && !game.World.Map.IsInInstance && !game.IsPreparingScenario)
        {
            DrawMultiplayerButton(actionSize);
        }
        if (game.IsPreparingScenario)
            ImGui.TextWrapped("Preparing arena: waiting for the native layout and entrance barrier.");
        if (game.Paused)
        {
            ImGui.TextColored(PausedColor, $"PAUSED — {game.Events.Elapsed:F2}s");
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Native animations/status displays may continue; simulation statuses stay frozen.");
        }
    }

    private void DrawSession()
    {
        multiplayerUi.DrawSessionStrip(PartyPanel, Chat);
        multiplayerUi.DrawSessionMessages(Selection);
    }

    // Sessions start from the inn, like any scenario.
    private void DrawMultiplayerButton(Vector2 size = default)
    {
        if (!ZoneControl.IsInInn() || Plugin.Game.World.Map.IsInInstance) return;
        ImGui.SameLine();
        if (MultiplayerButton.Draw(size)) _showMultiplayerSetup = true;
    }

    private void DrawSpectatorMode(AnoMech.Core.Game.Game game)
    {
        if (game.WatchedRole is { } watched)
            ImGui.TextUnformatted($"JESUS TAKE THE WHEEL — {PovLabels[(int)watched]}");
        var learnable = _selectedScenario is { SupportsLearnMode: true };
        var locked = game.IsScenarioActive || Plugin.Multiplayer.IsConnected;
        var mode = _spectator ? 2 : _learn && learnable ? 1 : 0;
        var toPlaying = game.SpectatorSwitchRefusal(false);
        var toWatching = game.SpectatorSwitchRefusal(true);
        Segment[] modes =
        [
            RunModes[0] with { Tooltip = toPlaying ?? RunModes[0].Tooltip, Enabled = toPlaying is null },
            RunModes[1] with
            {
                Tooltip = !learnable ? "Learn Mode isn't available for this scenario yet."
                    : toPlaying ?? "Learn Mode: you play your seat; the strat shows you where to go and grades you.",
                Enabled = learnable && toPlaying is null,
            },
            RunModes[2] with { Tooltip = toWatching ?? RunModes[2].Tooltip, Enabled = toWatching is null },
        ];
        ImGui.BeginDisabled(locked);
        if (DrawSegmented("run-mode", modes, ref mode, ImGui.GetContentRegionAvail().X))
        {
            _learn = mode == 1;
            _spectator = mode == 2;
            if (_spectator || _learn) _soloMode = false;
        }
        ImGui.EndDisabled();
        if (_learn && learnable && !_spectator) DrawLearnAssists(locked);
        ImGui.Spacing();
    }

    private static void DrawLearnAssists(bool locked)
    {
        var config = Plugin.Config;
        var pause = config.LearnPauseOnNewDebuffs;
        var slow = config.LearnSlowMotion;
        ImGui.BeginDisabled(locked);
        if (ImGui.Checkbox("Pause on new debuffs", ref pause)) { config.LearnPauseOnNewDebuffs = pause; config.Save(); }
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Pauses once your debuffs are handed out, or a boss line has to be decoded, so you can read them. Resume from the Learn Mode panel.");
        ImGui.SameLine();
        if (ImGui.Checkbox("Slow motion when it's time to move", ref slow)) { config.LearnSlowMotion = slow; config.Save(); }
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("The whole game, you included, runs at half speed from shortly before a spot is due until you reach it. More time to think, not more reach.");
        ImGui.EndDisabled();
    }

    private readonly record struct Segment(FontAwesomeIcon Icon, string Label, string? Tooltip = null, bool Enabled = true);

    private static readonly Segment[] RunModes =
    [
        new(FontAwesomeIcon.Gamepad, "Practice", "Normal Practice: play your seat alongside the bots."),
        new(FontAwesomeIcon.GraduationCap, "Learn"),
        new(FontAwesomeIcon.Dharmachakra, "JESUS TAKE THE WHEEL", "A bot plays your seat while you watch. Mouse camera control retained."),
    ];

    private static float SegmentIconGap => 5f * ImGuiHelpers.GlobalScale;

    private static float[] SegmentIconWidths(IReadOnlyList<Segment> segments)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var widths = segments.Select(s => ImGui.CalcTextSize(s.Icon.ToIconString()).X).ToArray();
        ImGui.PopFont();
        return widths;
    }

    private static float[] SegmentContentWidths(IReadOnlyList<Segment> segments, float[] iconWidths) =>
        segments.Select((s, i) => iconWidths[i] + SegmentIconGap + ImGui.CalcTextSize(s.Label).X).ToArray();

    // Each segment's width before spare track width is shared out.
    private static float[] SegmentWidths(IReadOnlyList<Segment> segments, float[]? contentWidths = null) =>
        (contentWidths ?? SegmentContentWidths(segments, SegmentIconWidths(segments)))
            .Select(w => w + ImGui.GetStyle().FramePadding.X * 4f).ToArray();

    // A pill track with one highlighted option, in place of a combo whose choices hide behind a click.
    private static bool DrawSegmented(string id, IReadOnlyList<Segment> segments, ref int selected, float width)
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        var style = ImGui.GetStyle();
        var inset = 2f * uiScale;
        var iconGap = SegmentIconGap;
        var height = ImGui.GetFrameHeight() + 2f * inset;

        var iconWidths = SegmentIconWidths(segments);
        var contentWidths = SegmentContentWidths(segments, iconWidths);
        var widths = SegmentWidths(segments, contentWidths);
        var spare = MathF.Max(0f, width - widths.Sum()) / segments.Count;
        for (var i = 0; i < widths.Length; i++) widths[i] += spare;

        var start = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        var rounding = style.FrameRounding + inset;
        draw.AddRectFilled(start, start + new Vector2(widths.Sum(), height), ImGui.GetColorU32(ImGuiCol.FrameBg), rounding);

        var changed = false;
        for (var i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            var segmentWidth = widths[i];
            var min = start + new Vector2(widths.Take(i).Sum(), 0f);
            ImGui.SetCursorScreenPos(min);
            ImGui.BeginDisabled(!segment.Enabled);
            if (ImGui.InvisibleButton($"##{id}-{i}", new Vector2(segmentWidth, height)) && selected != i)
            {
                selected = i;
                changed = true;
            }
            var hovered = ImGui.IsItemHovered();
            var active = selected == i;
            var pillMin = min + new Vector2(inset);
            var pillMax = min + new Vector2(segmentWidth, height) - new Vector2(inset);
            if (active)
                draw.AddRectFilled(pillMin, pillMax, ImGui.GetColorU32(SelectionColor), style.FrameRounding);
            else if (hovered)
                draw.AddRectFilled(pillMin, pillMax, ImGui.GetColorU32(ImGuiCol.FrameBgHovered), style.FrameRounding);

            var textColor = ImGui.GetColorU32(!segment.Enabled ? ImGuiCol.TextDisabled : ImGuiCol.Text);
            var x = min.X + (segmentWidth - contentWidths[i]) * 0.5f;
            var y = min.Y + (height - ImGui.GetTextLineHeight()) * 0.5f;
            ImGui.PushFont(UiBuilder.IconFont);
            draw.AddText(new Vector2(x, min.Y + (height - ImGui.GetTextLineHeight()) * 0.5f), textColor, segment.Icon.ToIconString());
            ImGui.PopFont();
            draw.AddText(new Vector2(x + iconWidths[i] + iconGap, y), textColor, segment.Label);
            ImGui.EndDisabled();
            if (segment.Tooltip is { } tip && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip(tip);
        }
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(widths.Sum(), height));
        return changed;
    }

    private bool SoloSelected => _selectedScenario is { SupportsSolo: true } && _soloMode;

    // A start replaces whatever run is standing, so it needs no Stop first.
    private void DrawStartButton(AnoMech.Core.Game.Game game, Vector2 size)
    {
        var solo = SoloSelected;
        var selection = Selection;
        var refusal = plugin.Runs.StartRefusal(selection, solo);
        var restart = game.ActiveScenario is { } active && active == _selectedScenario;
        var label = plugin.Runs.StartWaitingOn != null ? "Waiting..." : restart ? "Restart" : "Start";
        ImGui.BeginDisabled(refusal != null);
        if (DrawSemanticButton($"{label}###start", size, StartColor) && startClicks.Accept())
            plugin.Runs.Start(selection, solo);
        ImGui.EndDisabled();
        if (refusal != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(refusal);
    }

    // Reserves no layout width, so a long title cannot push the row past the window's width.
    private static float DrawScenarioTitle(string zone, string name, float width, float height)
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        var gap = 4f * uiScale;
        var start = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(0f, height));
        var hovered = ImGui.IsWindowHovered()
            && ImGui.IsMouseHoveringRect(start, start + new Vector2(width, height));

        var draw = ImGui.GetWindowDrawList();
        var y = start.Y + (height - ImGui.GetTextLineHeight()) * 0.5f;
        var zoneText = FitText(zone, width);
        draw.AddText(new Vector2(start.X, y), ImGui.GetColorU32(ImGuiCol.TextDisabled), zoneText);
        var nameX = ImGui.CalcTextSize(zoneText).X + gap;
        var nameText = zoneText == zone ? FitText(name, width - nameX) : "";
        if (nameText.Length > 0)
            draw.AddText(new Vector2(start.X + nameX, y), ImGui.GetColorU32(ImGuiCol.Text), nameText);

        if (hovered && (zoneText != zone || nameText != name))
            ImGui.SetTooltip($"{zone} {name}");
        return nameText.Length > 0 ? nameX + ImGui.CalcTextSize(nameText).X : ImGui.CalcTextSize(zoneText).X;
    }

    private static string FitText(string text, float width)
    {
        if (ImGui.CalcTextSize(text).X <= width) return text;
        const string ellipsis = "...";
        if (ImGui.CalcTextSize(ellipsis).X > width) return "";
        var low = 0;
        var high = text.Length;
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            if (ImGui.CalcTextSize(text[..mid].TrimEnd() + ellipsis).X <= width) low = mid;
            else high = mid - 1;
        }
        return text[..low].TrimEnd() + ellipsis;
    }

    // The live run's state, else how the selected scenario's last run ended.
    private (string Label, Vector4 Color) RunStatus(AnoMech.Core.Game.Game game)
    {
        if (game.Paused) return ("PAUSED", PausedColor);
        var idle = ("Idle", StyleColor(ImGuiCol.TextDisabled));
        if (game.LastRun is not { } run) return RunActive ? ("Running", RunningColor) : idle;
        if (run.Ended && run.Scenario != _selectedScenario) return idle;
        var status = run.Status;
        if (IsFailed(status)) return ("Failed", FailedColor);
        return status switch
        {
            SessionStatus.Succeeded => ("Cleared", RunningColor),
            SessionStatus.CompletedWithMistake => ("Cleared with mistakes", MistakeColor),
            _ when run.Ended => ("Stopped", StyleColor(ImGuiCol.TextDisabled)),
            SessionStatus.RunningWithMistake => ("Running with mistakes", MistakeColor),
            _ => ("Running", RunningColor),
        };
    }

    private static bool IsFailed(SessionStatus status)
        => status is SessionStatus.Failed or SessionStatus.Frozen or SessionStatus.CompletedFailed;

    // A run still playing, as opposed to one frozen or finished and only left standing.
    private static bool RunLive(AnoMech.Core.Game.Game game)
        => game.Status is SessionStatus.Running or SessionStatus.RunningWithMistake or SessionStatus.Failed;

    private static readonly string[] StatusLabels =
        ["PAUSED", "Idle", "Running", "Running with mistakes", "Failed", "Cleared", "Cleared with mistakes", "Stopped"];

    // DrawStatusOverlay's dot, gap and widest label.
    private static float StatusOverlayWidth()
        => 10f * ImGuiHelpers.GlobalScale + StatusLabels.Max(l => ImGui.CalcTextSize(l).X);

    private static void DrawStatusOverlay(
        string label,
        Vector4 color,
        float right,
        float minimumX,
        float top,
        float height,
        IReadOnlyList<RunIssue>? issues = null)
        => DrawStatusOverlay(label, color, right, minimumX, top, height, ImGui.GetWindowDrawList(), issues, hoverChecked: true);

    private static void DrawStatusOverlay(
        string label,
        Vector4 color,
        float right,
        float minimumX,
        float top,
        float height,
        ImDrawListPtr drawList,
        IReadOnlyList<RunIssue>? issues,
        bool hoverChecked)
    {
        var uiScale = ImGuiHelpers.GlobalScale;
        var radius = 3f * uiScale;
        var diameter = radius * 2f;
        var gap = 4f * uiScale;
        var textSize = ImGui.CalcTextSize(label);
        var fullWidth = diameter + gap + textSize.X;
        var x = right - fullWidth;
        var drawLabel = x >= minimumX;
        if (!drawLabel)
            x = right - diameter;
        if (x < minimumX) return;

        drawList.AddCircleFilled(
            new Vector2(x + radius, top + height * 0.5f),
            radius,
            ImGui.GetColorU32(color));
        if (drawLabel)
            drawList.AddText(
                new Vector2(x + diameter + gap, top + (height - textSize.Y) * 0.5f),
                ImGui.GetColorU32(color),
                label);

        if (issues is null || (hoverChecked && !ImGui.IsWindowHovered())
            || !ImGui.IsMouseHoveringRect(new Vector2(x, top), new Vector2(right, top + height))) return;
        ImGui.BeginTooltip();
        foreach (var issue in issues)
            ImGui.TextUnformatted($"{issue.Time,6:F1}s  {issue.Description}");
        ImGui.EndTooltip();
    }

    private static bool DrawSemanticButton(string label, Vector2 size, Vector4 color)
    {
        PushSemanticColors(color);
        var clicked = ImGui.Button(label, size);
        PopSemanticColors();
        return clicked;
    }

    internal static void PushSemanticColors(Vector4 color)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, color);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, AdjustColor(color, 1.16f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, AdjustColor(color, 0.84f));
    }

    internal static void PopSemanticColors() => ImGui.PopStyleColor(3);

    private static void PushSelectedScenarioStyle()
    {
        ImGui.PushStyleColor(ImGuiCol.Button, BlendColor(StyleColor(ImGuiCol.Button), SelectionColor, 0.78f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, SelectionHoveredColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, SelectionActiveColor);
    }

    private static void PushScenarioHoverStyle()
    {
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, HoverColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, SelectionActiveColor);
    }

    private static void DrawSelectionAccent()
    {
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var accentWidth = 3f * ImGuiHelpers.GlobalScale;
        ImGui.GetWindowDrawList().AddRectFilled(
            min,
            new Vector2(min.X + accentWidth, max.Y),
            ImGui.GetColorU32(SelectionColor));
    }

    private bool ZoneContains(IZone zone, IScenario? scenario) =>
        scenario != null && Plugin.Game.Catalog.PhasesOf(zone).Any(p => Plugin.Game.Catalog.ScenariosOf(p).Contains(scenario));

    private static Vector4 StyleColor(ImGuiCol color) => *ImGui.GetStyleColorVec4(color);

    private static Vector4 BlendColor(Vector4 from, Vector4 to, float amount) =>
        Vector4.Lerp(from, to, amount);

    private static Vector4 AdjustColor(Vector4 color, float factor) => new(
        Math.Clamp(color.X * factor, 0f, 1f),
        Math.Clamp(color.Y * factor, 0f, 1f),
        Math.Clamp(color.Z * factor, 0f, 1f),
        color.W);

    private void DrawSoloOption(AnoMech.Core.Game.Game game)
    {
        if (!_selectedScenario!.SupportsSolo || _spectator || _learn) return;
        var running = RunLive(game);
        ImGui.BeginDisabled(running);
        ImGui.Checkbox("Solo", ref _soloMode);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(running
                ? "Stop the current scenario before changing the run mode."
                : "Run without simulated party members or party AI.");
    }

    // God mode and auto-restart are disabled while a session is being set up or is live; forced
    // off, not just disabled, so a stale value can't apply.
    private static void DrawRunOptions(AnoMech.Core.Game.Game game, PracticeLoop practice, bool mpActive)
    {
        ImGui.Spacing();
        var difficulty = (int)Plugin.Config.BotDifficulty;
        ImGui.BeginDisabled(game.IsScenarioActive);
        Segment[] difficulties =
        [
            new(FontAwesomeIcon.Feather, "Easy Bots"),
            new(FontAwesomeIcon.Fire, "Hard Bots", "Hard preserves required communication and hazard escape windows."),
        ];
        if (DrawSegmented("bot-difficulty", difficulties, ref difficulty, 240f * ImGuiHelpers.GlobalScale))
        { Plugin.Config.BotDifficulty = (BotDifficulty)difficulty; Plugin.Config.Save(); }
        var showParty = Plugin.Config.ShowSimulatedParty;
        if (ImGui.Checkbox("Show Simulated Party", ref showParty))
        { Plugin.Config.ShowSimulatedParty = showParty; Plugin.Config.Save(); }
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip("Bot settings apply on the next start. Invisible bots remove body-language cues and bot-only local markers; tethers and encounter effects remain. Hard preserves required communication and hazard escape windows.");
        if (mpActive) game.GodMode = false;
        ImGui.BeginDisabled(mpActive || game.WatchedRole is not null);
        var god = mpActive || game.WatchedRole is not null ? false : Plugin.Config.PracticeGodMode;
        if (ImGui.Checkbox("God Mode", ref god))
        { game.GodMode = god; Plugin.Config.PracticeGodMode = god; Plugin.Config.Save(); }
        ImGui.EndDisabled();
        if (mpActive && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(MpDisabledReason);
        ImGui.SameLine();
        // A host rerunning on its own would desync the session, so this is solo-only.
        if (mpActive) practice.AutoRestart = false;
        ImGui.BeginDisabled(mpActive);
        var autoRestart = practice.AutoRestart;
        if (ImGui.Checkbox("Auto-restart", ref autoRestart)) practice.AutoRestart = autoRestart;
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(mpActive
                ? MpDisabledReason
                : practice.AutoDisableAutoRestart
                    ? "Restart the same scenario immediately after a successful run. A failed run turns this back off."
                    : "Restart the same scenario after every run, failed or not (Settings: Disable auto-restart on failure is off).");
        ImGui.SameLine();
        ImGui.TextDisabled($"Streak: {practice.Streak}");
    }

    // Drawn below the strat picker for scenarios that declare WaymarkPresets. _selectedWaymark
    // is the index passed to RunScenario on Start; changing it while a scenario is loaded
    // re-places the markers immediately (same live-feedback loop as the position readout).
    private void DrawWaymarkSelector()
    {
        if (_selectedScenario is null) return;
        var presets = _selectedScenario.Phase.Zone.WaymarkPresets;
        if (presets.Count <= 1) return;
        if (_selectedWaymark < 0 || _selectedWaymark >= presets.Count) _selectedWaymark = 0;

        var labels = new string[presets.Count];
        for (var i = 0; i < presets.Count; i++) labels[i] = presets[i].Name;

        SettingsGrid.Row("Waymarks:");
        ImGui.SetNextItemWidth(SetupDropdownWidth * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("##waymarks", ref _selectedWaymark, labels, labels.Length))
        {
            _waymarkMemory[_selectedScenario.Phase.Zone] = _selectedWaymark;
            if (Plugin.Game.World.Map.IsInInstance)
                Plugin.Game.World.PlaceWaymarks(presets[_selectedWaymark].Markers);
        }
    }

    private void DrawRoleSelector()
    {
        var idx = _roleOverride is { } role ? (int)role + 1 : 0;
        SettingsGrid.Row("Role:");
        ImGui.SetNextItemWidth(SetupDropdownWidth * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("##role", ref idx, RoleLabels, RoleLabels.Length))
            _roleOverride = idx == 0 ? null : (PartyRole)(idx - 1);
    }

    // Only meaningful when a scenario offers more than one strat; hidden otherwise.
    // When the scenario declares StratGroups, a region-button row is drawn above the
    // dropdown and the dropdown is filtered to the selected region.
    private void DrawStratSelector(bool mpGuest)
    {
        if (_selectedScenario is null) return;
        var strats = _selectedScenario.AiStrats;
        var groups = StratGroups(_selectedScenario);
        if (groups.Count == 0 && strats.Count <= 1) return;
        ImGui.BeginDisabled(mpGuest);
        if (groups.Count > 0)
            DrawGroupedStratSelector(strats, groups);
        else
        {
            var labels = new string[strats.Count];
            for (var i = 0; i < strats.Count; i++) labels[i] = strats[i].SelectionLabel;
            SettingsGrid.Row("Strategy:");
            ImGui.SetNextItemWidth(SetupDropdownWidth * ImGuiHelpers.GlobalScale);
            if (ImGui.Combo("##strat", ref _selectedStrat, labels, labels.Length)) SaveStrategy();
        }
        ImGui.EndDisabled();
        if (mpGuest && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Only the host's selection is used in multiplayer.");
    }

    // Region buttons + a region-filtered strat dropdown, over the pick ReconcileStrat keeps valid.
    private void DrawGroupedStratSelector(IReadOnlyList<IScenarioAi> strats, IReadOnlyList<string> groups)
    {
        SettingsGrid.Row("Region:");
        for (var i = 0; i < groups.Count; i++)
        {
            if (i > 0) ImGui.SameLine();
            var group = groups[i];
            var selected = _selectedStratGroup == group;
            if (selected) ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
            ImGui.PushID($"region{i}");
            if (ImGui.Button(group))
            {
                _selectedStratGroup = group;
                _stratGroupMemory[_selectedScenario!] = group; // remember across scenario switches
                ReconcileStrat();
                SaveStrategy();
            }
            ImGui.PopID();
            if (selected) ImGui.PopStyleColor();
        }

        var filtered = RegionStrats(strats);
        SettingsGrid.Row("Strategy:");
        if (filtered.Count == 0)
        {
            ImGui.TextDisabled("(no strats for this region yet)");
            return;
        }

        var localIdx = filtered.IndexOf(_selectedStrat);
        var labels = new string[filtered.Count];
        for (var i = 0; i < filtered.Count; i++) labels[i] = strats[filtered[i]].SelectionLabel;
        ImGui.SetNextItemWidth(SetupDropdownWidth * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("##strat", ref localIdx, labels, labels.Length))
        {
            _selectedStrat = filtered[localIdx];
            SaveStrategy();
        }
    }

    // Grouped scenarios need a real strat in the active region.
    private bool HasStartableStrat()
    {
        if (_selectedScenario is not { } scenario) return false;
        if (StratGroups(scenario).Count == 0) return true;
        var strats = scenario.AiStrats;
        return _selectedStrat >= 0 && _selectedStrat < strats.Count
            && strats[_selectedStrat].Region == _selectedStratGroup;
    }

    private static bool GroupsContain(IReadOnlyList<string> groups, string? group)
    {
        if (group is null) return false;
        for (var i = 0; i < groups.Count; i++)
            if (groups[i] == group) return true;
        return false;
    }

    private void DrawLocationHint()
    {
        if (ZoneControl.IsInInn()) return;
        ImGui.TextDisabled("Scenarios only run in an inn");
        ImGui.SameLine();
        ImGuiComponents.HelpMarker("Scenarios can only be started from an inn — return to one to run a scenario.");
    }
}
