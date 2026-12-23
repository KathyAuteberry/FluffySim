using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Text;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Core.Game;

public enum SessionMode
{
    // Single player.
    Local,
    // Runs the scenario for a multiplayer lobby.
    Host,
    // Sets the same stage but never runs or ticks the scenario's own logic; the host's packets
    // drive the run.
    Peer,
}

// One scenario run inside an InstanceSession, from Start to the reset, restart or leave that Ends
// it. Owns everything a restart has to redo: seating the party, the scenario's spawns and
// timeline, the run's death/mistake bookkeeping and its music.
public sealed class ScenarioSession
{
    // How long Events has to stay empty before it counts as "reached the end cleanly". Covers a
    // death whose failure check trails a few frames behind the scenario's own last scheduled
    // action.
    private const float MechanicResultSettleSeconds = 1f;
    private const float MistakeMarkCooldownSeconds = 1f;

    // Bardam's Mettle's Success/Failure marks (Checkmark/X): unnamed actions whose AnimationEnd
    // gimmick timeline plays the mark on the target. Every player in the party gets the run's.
    public const uint MechanicSuccessActionId = 9450;
    public const uint MechanicFailureActionId = 9451;

    // The dungeon's invisible helper, which casts both marks at each player.
    public const uint MarkHelperBNpcBase = 0x18D6;
    private const float FreezeDelaySeconds = 5f;
    // Spared deaths this close together count as one wipe. Longer would add up unrelated mistakes.
    private const float WipeWindowSeconds = 10f;
    private static readonly EnemySpawnConfig MarkHelper = new(BNpcBaseId: MarkHelperBNpcBase, Level: 1,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper);

    private readonly SimWorld world;
    private readonly InstanceSession instance;
    private readonly RunScenarioParams run;
    private readonly IReadOnlyList<PartySlot?> roster;

    private float elapsed;
    private float leadInRemaining;
    private float? finishedElapsed;
    private bool resultReported;
    private bool firstDeathShown;
    private bool freezeScheduled;
    // Godmode deaths never set deathOccurred, so this is the only mistake signal spanning both modes.
    private float? lastMistakeElapsed;
    // With mechanicFailed, the source of truth for "did this run fail": a queue running dry says
    // nothing about either.
    private bool deathOccurred;
    private bool mechanicFailed;
    // God Mode only: a real death freezes the run by itself.
    private bool wiped;
    private readonly Dictionary<PartyRole, float> sparedAt = [];
    private readonly List<RunIssue> issues = [];
    private SimEnemy? markHelper;

    public IScenario Scenario => run.Scenario;
    public PartyRole? WatchedRole => run.WatchedRole;
    internal RunScenarioParams Parameters => run;
    public SessionMode Mode { get; }

    // Set once the post-first-death freeze timer fires; Game stops ticking the sim while true.
    public bool Paused { get; private set; }

    // Deaths (godmode's too) and failed mechanics, in the order they happened.
    public IReadOnlyList<RunIssue> Issues => issues;
    public bool Ended { get; private set; }

    private bool HasFailed => deathOccurred || mechanicFailed || wiped;

    // The verdict is in: nothing that happens to whoever still stands around changes it. A peer
    // never reaches one of its own; the host decides.
    public bool IsOver => Mode != SessionMode.Peer && (Paused || resultReported);

    public SessionStatus Status =>
        Paused ? SessionStatus.Frozen
        : HasFailed ? (resultReported ? SessionStatus.CompletedFailed : SessionStatus.Failed)
        : resultReported ? (lastMistakeElapsed is null ? SessionStatus.Succeeded : SessionStatus.CompletedWithMistake)
        : lastMistakeElapsed is null ? SessionStatus.Running
        : SessionStatus.RunningWithMistake;

    // Raised once, when the timeline ran dry and stayed so with the run not failed. clean: no
    // mistake marked either.
    public event Action<bool>? Finished;
    // Raised once, when a failed run is over: frozen after a death, or its timeline ran dry.
    public event Action? FailureSettled;
    public event Action<string>? MechanicFailed;

    private ScenarioSession(SimWorld world, InstanceSession instance, RunScenarioParams run, IReadOnlyList<PartySlot?> roster)
    {
        this.world = world;
        this.instance = instance;
        this.run = run;
        this.roster = roster;
        Mode = instance.Mode;
    }

    // Null, with why, when the run can't start in `instance`. Touches nothing, so a refused restart
    // leaves the current run playing.
    public static ScenarioSession? Create(SimWorld world, InstanceSession instance, RunScenarioParams run, out string? refusal)
    {
        refusal = Refusal(instance, run, out var roster);
        if (refusal is null) return new ScenarioSession(world, instance, run, roster!);
        Plugin.Log.Warning($"ScenarioSession: refusing to start {run.Scenario.Name} -- {refusal}.");
        return null;
    }

    private static string? Refusal(InstanceSession instance, RunScenarioParams run, out IReadOnlyList<PartySlot?>? roster)
    {
        roster = null;
        var scenario = run.Scenario;
        if (!instance.IsLoaded || instance.Zone != scenario.Phase.Zone) return $"not in {scenario.Phase.Zone.Name}";
        // A deferred start may land in a state the click didn't see.
        if (Natives.Zone.StartBlockedReason(out _) is { } blocked) return blocked;

        // Per-player settings the fight can't produce together. Empty for a peer and for solo,
        // so only a host's own setup is refused here; this is the funnel every entry point
        // (both windows, /ano start) passes through.
        if (scenario.SettingsConflicts is { Count: > 0 } conflicts)
        {
            foreach (var conflict in conflicts)
                Plugin.Log.Warning($"ScenarioSession: {scenario.Name} settings conflict -- {conflict}");
            return "impossible scenario settings";
        }

        var player = Natives.BattleCharas.LocalPlayer;
        if (!player.Exists) return "no local player";

        var layout = scenario.Party;
        if (run.Party.SeatingRefusal(layout) is { } seating) return seating;
        var seated = run.Party.Roster(player.ClassJob, layout);
        roster = seated;
        if (instance.Mode != SessionMode.Peer && layout.Seats.Any(role => seated[(int)role] is null))
        {
            if (!scenario.SupportsSolo) return $"{scenario.Name} does not support Solo mode";
            if (run.SelectedAi is not null) return "a strat needs a full party";
        }
        if (run.WatchedRole is { } watched)
        {
            if (instance.Mode != SessionMode.Local) return "spectator mode is local only";
            if (!Enum.IsDefined(watched)) return "invalid POV role";
            if (run.SelectedAi is null) return "spectator mode needs a strat";
            if (!layout.Has(watched)) return "the watched seat is not in this duty";
            foreach (var seat in layout.Seats)
                if (roster[(int)seat] is not BotSlot) return "spectator mode needs a bot in every seat";
            if (!Natives.SpectatorCamera.Available) return "native actor-follow camera is unavailable";
        }
        return null;
    }

    public void Start(int? preparedSeed = null)
    {
        if (!instance.IsLoaded) throw new InvalidOperationException("The simulation zone is no longer loaded.");
#if DEBUG
        // Here rather than in scenario.Run (which peers skip).
        DiagnosticLog.Clear();
#endif
        world.Events.Clear();
        var phase = Scenario.Phase;
        var zone = phase.Zone;
        world.PlaceWaymarks(ResolveWaymarks(zone, run.SelectedWaymark));
        var seed = preparedSeed ?? run.Seed ?? Random.Shared.Next();
        world.Reseed(seed);
        world.Failed += OnMechanicFailed;
        Plugin.Log.Info($"Game: {Scenario.Name} seed {seed}");
        world.ApplyParty(roster, run.Scenario.Party);
        if (run.WatchedRole is { } watched)
        {
            Natives.UserActions.OnSpectatorStart();
            world.Party.SetWatchedRole(watched);
            world.OnDespawn(Natives.SpectatorCamera.End);
            Natives.SpectatorCamera.Begin(world.Party.Get(watched)!.Proxy!);
        }
        world.Map.BeginPhase();
        zone.RunClientSetup(world);
        phase.RunClientSetup(world);
        instance.ApplyPhase(phase);
        instance.NoteRunStarted();
        Natives.Director.Commence();
        // zone.Run also creates the arena boundary PlacePlayer's out-of-arena check reads, so that
        // check no-ops for a peer.
        if (Mode != SessionMode.Peer)
        {
            // Log-and-rethrow, so the exception reaches our own log too.
            world.SimEvents.Listener = Scenario;
            if (zone.DutyInitData is { } duty) world.SpawnHelperPool(duty.HelperPool);
            try
            {
                zone.Run(world);
                phase.Run(world);
                Scenario.RunLeadIn(world);
            }
            catch (Exception e)
            {
                DiagnosticLog.Warn($"[ScenarioSession.Start] zone/phase/scenario lead-in threw -- scenario load aborted here: {e}");
                throw;
            }
            if (Plugin.Config.EnableMechanicResultMarks) markHelper = world.SpawnEnemy(MarkHelper);
        }
        instance.PlacePlayer();
        TakeStartPlacements();
        if (run.WatchedRole is null) Natives.UserActions.OnScenarioStart();
        leadInRemaining = MathF.Max(0f, Scenario.LeadInSeconds);
        var leadIn = leadInRemaining > 0f ? $", fight in {leadInRemaining:0.#} s" : "";
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[FluffySim] Starting: {Scenario.FullName()}{(Mode == SessionMode.Local ? " (Solo)" : "")}{leadIn}" });
        if (leadInRemaining <= 0f) StartFight();
    }

    // Each client places its own player; the host places the bots.
    private void TakeStartPlacements()
    {
        foreach (var role in Scenario.Party.Seats)
        {
            if (Scenario.StartPlacement(role) is not { } placement || world.Party.Get(role) is not { } member) continue;
            if (member is SimPlayer || (Mode != SessionMode.Peer && world.Party.IsBotDriven(member))) member.SetPosition(placement);
        }
    }

    // Game holds the event clock while this is true.
    public bool InLeadIn => leadInRemaining > 0f;

    // Reached from the frame tick when a lead-in ends, so it rechecks the stay itself.
    private void StartFight()
    {
        if (!instance.IsLoaded) return;
        if (Mode != SessionMode.Peer)
        {
            try
            {
                Scenario.Run(world, run.SelectedAi);
            }
            catch (Exception e)
            {
                DiagnosticLog.Warn($"[ScenarioSession.Start] scenario.Run threw -- scenario load aborted here: {e}");
                throw;
            }
        }
        // Both host and peer: RunInstanceEvents carries no RNG/AI/damage-check dependency.
        Scenario.RunInstanceEvents(world);
        StartMusic();
    }

    public void Tick(float deltaSeconds)
    {
        if (InLeadIn)
        {
            leadInRemaining -= deltaSeconds;
            if (!InLeadIn) StartFight();
            return;
        }
        if (Mode == SessionMode.Peer) return;
        elapsed += deltaSeconds;
        Scenario.Tick(deltaSeconds, elapsed);
        UpdateMechanicResult(deltaSeconds);
    }

    // Infers a clean run from Events running dry and staying empty, rather than needing each
    // scenario to report its own completion.
    private void UpdateMechanicResult(float deltaSeconds)
    {
        if (resultReported) return;
        if (!world.Events.IsEmpty)
        {
            finishedElapsed = null;
            return;
        }
        finishedElapsed = (finishedElapsed ?? 0f) + deltaSeconds;
        if (finishedElapsed < MechanicResultSettleSeconds) return;
        resultReported = true;
        Natives.Bgm.Reset();
        if (HasFailed)
        {
            SettleFailure();
            return;
        }
        var clean = lastMistakeElapsed is null;
        if (clean) PlayMark(MechanicSuccessActionId);
        AnnounceFinish(clean);
        Finished?.Invoke(clean);
    }

    private void AnnounceFinish(bool clean)
    {
        var text = clean ? "Finished: cleared." : "Finished: cleared with mistakes.";
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[FluffySim] {text}" });
        // The mark only says "clean", and only when it's on.
        if (!clean || markHelper is not { IsActive: true }) Plugin.ToastGui.ShowNormal(text);
    }

    // A death reported in this run, godmode or not: the first one's overlay, and the mistake mark.
    public bool HasMistake => lastMistakeElapsed is not null;

    public void RecordMistake()
    {
        lastMistakeElapsed = elapsed;
    }

    public void OnDeathReported(string describedTarget, string cause)
    {
        issues.Add(new RunIssue(elapsed, $"{describedTarget} died: {cause}"));
        if (!firstDeathShown)
        {
            firstDeathShown = true;
            Plugin.ToastGui.ShowError($"{describedTarget} died: {cause}");
        }
        MarkMistake();
    }

    private void OnMechanicFailed(string reason, bool freeze)
    {
        if (IsOver) return;
        mechanicFailed = true;
        issues.Add(new RunIssue(elapsed, reason));
        DiagnosticLog.Warn($"[ScenarioSession] Mechanic failed at t={elapsed:F2}: {reason}");
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[AnoMech] Mechanic failed: {reason}" });
        MarkMistake();
        MechanicFailed?.Invoke(reason);
        if (freeze) ScheduleFreeze();
    }

    private void MarkMistake()
    {
        if (lastMistakeElapsed is { } last && elapsed - last <= MistakeMarkCooldownSeconds) return;
        lastMistakeElapsed = elapsed;
        PlayMark(MechanicFailureActionId);
    }

    private void SettleFailure()
    {
        var lines = string.Join("; ", issues.Select(i => $"{i.Description} ({i.Time:F1}s)"));
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[AnoMech] Run failed: {lines}" });
        FailureSettled?.Invoke();
    }

    private void PlayMark(uint actionId)
    {
        if (Plugin.Config.EnableMechanicResultMarks && markHelper is { IsActive: true } helper)
            foreach (var target in MarkTargets().ToList()) helper.Cast(actionId, target, animationLock: 0f);
    }

    // A watched run seats no player, so its marks go on the member the camera follows.
    private IEnumerable<SimCharacter> MarkTargets()
        => run.WatchedRole is { } watched
            ? world.Party.Get(watched) is { } member ? [member] : []
            : world.Party.Players();

    // A death that took a member down; the first one freezes the run 5s later.
    public void OnKilled()
    {
        deathOccurred = true;
        Natives.Bgm.Reset();
        ScheduleFreeze();
    }

    // A death God Mode spared. One is survivable, and so is a run of them; the whole party going down
    // together is not. Local only, as God Mode is. Alone, every mistake would be the whole party, so a solo run plays on.
    public void OnDeathSpared(PartyRole role)
    {
        sparedAt[role] = elapsed;
        if (wiped || Mode != SessionMode.Local) return;
        var members = world.Party.AllMembers().OfType<ISimPartyMember>().ToList();
        if (members.Count < 2 || !members.All(IsDown)) return;
        wiped = true;
        DiagnosticLog.Info($"[ScenarioSession] The whole party would be down at t={elapsed:F2}.");
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[FluffySim] The whole party wiped; stopping in {FreezeDelaySeconds:0} seconds." });
        Natives.Bgm.Reset();
        ScheduleFreeze();

        bool IsDown(ISimPartyMember member)
            => member.Dead || sparedAt.TryGetValue(member.Role, out var at) && elapsed - at <= WipeWindowSeconds;
    }

    private void ScheduleFreeze()
    {
        if (freezeScheduled) return;
        freezeScheduled = true;
#if DEBUG
        AnoMech.Windows.DamageDebugWindow.Instance?.Freeze();
#endif
        world.Events.Add(FreezeDelaySeconds, () =>
        {
            Paused = true;
            SettleFailure();
        });
    }

    public void End()
    {
        Ended = true;
        world.Failed -= OnMechanicFailed;
        world.Events.Clear();
        world.Despawn();
#if DEBUG
        AnoMech.Windows.DamageDebugWindow.Instance?.ResetFreeze();
#endif
    }

    private void StartMusic()
    {
        var phase = Scenario.Phase;
        DiagnosticLog.Info($"[Bgm] Suppress scenario BGM: {(Plugin.Config.SuppressBgm ? "on" : "off")}.");
        if (!Plugin.Config.SuppressBgm && PhaseMusic.TrackFor(Scenario) != 0)
            world.PlayBgm(PhaseMusic.TrackFor(Scenario), Scenario.BgmSecondsAtStart);
    }

    // The selected preset, or [0] as the default.
    private static IReadOnlyList<Waymark> ResolveWaymarks(IZone zone, int selectedWaymark)
    {
        var presets = zone.WaymarkPresets;
        if (selectedWaymark >= 0 && selectedWaymark < presets.Count)
            return presets[selectedWaymark].Markers;
        return presets[0].Markers;
    }
}

public sealed record RunIssue(float Time, string Description);
