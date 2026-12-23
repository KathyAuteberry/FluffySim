using System;
using AnoMech.Core.Game.Learn;
using System.Linq;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using Dalamud.Game.Text;

namespace AnoMech.Core.Game;

// High-level orchestrator: owns the World, holds the scenario catalog, and routes UI calls to
// the current InstanceSession (the zone stay) and ScenarioSession (the run inside it).
public sealed class Game : IDisposable
{
    public EventScheduler Events { get; } = new();
    public SimWorld World { get; }  
    public ScenarioCatalog Catalog { get; } = ScenarioCatalog.Create();
    public float EventTimeScale { get; set; } = 1f;
    private bool godMode;
    public bool GodMode
    {
        get => godMode;
        set => godMode = WatchedRole is null && value;
    }
    private readonly System.Collections.Generic.Dictionary<(PartyRole, uint?, string), float> godMistakeTimes = [];
    
    public SimPlayer? Player => World.Party.Player;
    public IZone? Zone => instance?.Zone;
    public SessionMode? Mode => instance?.Mode;
    public IScenario? ActiveScenario => run?.Scenario;
    public PartyRole? WatchedRole => run?.WatchedRole;
    private bool? staySpectating;
    public float EventClockNow => Events.Elapsed;
    public bool HasScenarioSucceeded => Status == SessionStatus.Succeeded;
    public bool IsScenarioActive => run is not null;
    public bool HasScenarioMistake => run?.HasMistake ?? false;
    private bool paused;
    private ILocalPlayerInput? pauseInputOwner;
    private (bool Status, bool Control)? pauseConditions;
    public IReadOnlyList<PausedCharacterStatuses> PauseStatuses { get; private set; } = [];
    public bool CanPause => run is not null && Status is SessionStatus.Running or SessionStatus.RunningWithMistake
        && instance?.IsLoaded == true;
    public LearnAssist? LearnAssist { get; private set; }
    public bool Paused
    {
        get => paused || (run?.Paused ?? false);
        set
        {
            if (!value) { ReleasePause(true); return; }
            if (paused || !CanPause) return;
            try
            {
                Natives.UserActions.OnPause();
                PauseStatuses = World.Party.AllMembers().Concat(World.Children.OfType<SimCharacter>())
                    .Distinct().Select(c => new PausedCharacterStatuses(c, c is SimPlayer local ? local.LocalPose : new(c.Position, c.Rotation),
                        c.Proxy?.Rotation ?? c.Rotation, Array.AsReadOnly(c.ActiveStatuses.Select(s => s.Snapshot).ToArray()))).ToArray();
                foreach (var snapshot in PauseStatuses) snapshot.Character.FreezePausePose(snapshot.Pose);
                pauseInputOwner = Natives.PlayerInput;
                pauseInputOwner.PauseInput = true;
                pauseConditions = (Natives.PlayerConditions.StatusAffliction, Natives.PlayerConditions.ControlAffliction);
                Natives.PlayerConditions.SetAfflictions(true, true);
                World.PracticeInvulnerability.Suspended = true;
                World.PracticeAntiKnockback.Suspended = true;
                Events.Suspended = true;
                paused = true;
                Natives.Bgm.Pause();
            }
            catch { ReleasePause(); throw; }
        }
    }

    public void CancelPause() => ReleasePause();

    private void ReleasePause(bool restorePoses = false)
    {
        paused = false;
        LearnAssist?.OnResumed();
        try { Natives.Bgm.Resume(); }
        catch (Exception e) { DiagnosticLog.Warn($"[Game] Resuming the music threw: {e.Message}"); }
        try
        {
            if (restorePoses && instance?.IsLoaded == true)
                foreach (var snapshot in PauseStatuses)
                    snapshot.Character.RestorePausePose(snapshot.Pose, snapshot.NativeRotation);
        }
        finally
        {
            try { Natives.UserActions.OnResume(); }
            finally
            {
                if (pauseInputOwner is { } input) input.PauseInput = false;
                pauseInputOwner = null;
                try
                {
                    if (pauseConditions is { } conditions)
                        Natives.PlayerConditions.SetAfflictions(conditions.Status, conditions.Control);
                }
                finally
                {
                    pauseConditions = null;
                    foreach (var snapshot in PauseStatuses) snapshot.Character.FreezePausePose(null);
                    PauseStatuses = [];
                    World.PracticeInvulnerability.Suspended = false;
                    World.PracticeAntiKnockback.Suspended = false;
                    Events.Suspended = false;
                }
            }
        }
    }
    public SessionStatus Status => run?.Status ?? (instance is null ? SessionStatus.Offline : SessionStatus.InZone);
    // The current run, else the one that ended last, so its result outlives a Stop.
    public ScenarioSession? LastRun => run ?? endedRun;
    
    // bool: a local run, not a multiplayer one.
    public event Action<RunScenarioParams, bool>? RunStarted;
    public event Action<bool>? RunFinished;
    public event Action? RunFailed;
    public event Action<string>? MechanicFailed;
    // statusId names the status that killed, for a death no action dealt (DieOfStatus).
    public event Action<PartyRole, string, uint?, ushort?>? PartyMemberKilled;
    // Back in the inn: a Leave, or the native zone going away under the stay.
    public event Action? InstanceExited;

    private InstanceSession? instance;
    private ScenarioSession? run;
    private ScenarioSession? endedRun;

    public static string DisplayName(IScenario scenario)
        => scenario.DisplayNameOverride ?? (string.IsNullOrEmpty(scenario.Phase.Name) ? scenario.MenuName : $"{scenario.Phase.Name} {scenario.MenuName}");

    public static string FullName(IScenario scenario)
        => $"{scenario.Phase.Zone.Name} — {(string.IsNullOrEmpty(scenario.Phase.Name) ? scenario.Name : $"{scenario.Phase.Name} {scenario.Name}")}";

    public Game()
    {
        World = new SimWorld(Events);
        Events.ActionFailed += CancelPause;
    }


    public void ZoneIn(IZone zone, SessionMode mode, Action<string?>? resolved = null, IPhase? entryPhase = null)
    {
        Natives.Zone.EndSpeedBuffs();
        Deferred(() => ZoneInNow(zone, mode, entryPhase), resolved);
    }

    public void StartScenario(RunScenarioParams p, Action<string?>? resolved = null)
        => Deferred(() => StartScenarioNow(p), resolved);

    private (RunScenarioParams Params, int Seed, Action<string?>? Resolved, bool Start)? pendingStart;
    private float preparationSeconds;
    public bool IsPreparingScenario => pendingStart is not null;

    // Party packets and phase changes must follow native layout completion, or the load can
    // erase them. The entrance barrier has its own attachment/open lifecycle after that.
    public void EnterAndStart(RunScenarioParams p, SessionMode mode, Action<string?>? resolved = null)
    {
        var zone = p.Scenario.Phase.Zone;
        if (Zone == zone && Mode == mode)
        {
            if (instance?.IsReadyForRun == true) StartScenario(p, resolved);
            else QueueStart(p, resolved);
            return;
        }
        ZoneIn(zone, mode, refusal =>
        {
            if (refusal != null)
            {
                resolved?.Invoke(refusal);
                return;
            }
            QueueStart(p, resolved);
        }, p.Scenario.Phase);
    }

    public void PrepareRun(RunScenarioParams p, Action<string?>? resolved = null)
        => Plugin.Framework.Run(() =>
        {
            if (instance is null || instance.Zone != p.Scenario.Phase.Zone)
            {
                resolved?.Invoke($"not in {p.Scenario.Phase.Zone.Name}");
                return;
            }
            QueueStart(p, resolved, start: false);
        });

    private void QueueStart(RunScenarioParams p, Action<string?>? resolved, bool start = true)
    {
        CancelPendingStart();
        pendingStart = (p, p.Seed ?? Random.Shared.Next(), resolved, start);
        preparationSeconds = 0f;
    }

    private void CancelPendingStart()
    {
        var canceled = pendingStart;
        pendingStart = null;
        canceled?.Resolved?.Invoke("scenario preparation canceled");
    }

    private void TickPreparation(float deltaSeconds)
    {
        if (pendingStart is not { } start) return;
        if (instance?.IsReadyForRun != true)
        {
            preparationSeconds += deltaSeconds;
            if (preparationSeconds < 60f && instance?.IsLoaded == true) return;
            pendingStart = null;
            start.Resolved?.Invoke("native arena preparation did not finish; leave and retry");
            DiagnosticLog.Warn("[Game] Native arena preparation did not finish; no party or mechanic was started.");
            return;
        }
        pendingStart = null;
        Deferred(() =>
        {
            PrepareRunNow(start.Params, start.Seed);
            return start.Start ? StartScenarioNow(start.Params, start.Seed) : null;
        }, start.Resolved);
    }

    // The player is either seated in the party or parked outside it for the whole stay, so the
    // mode a stay began with holds until it is left, also between runs.
    public string? SpectatorSwitchRefusal(bool spectate)
        => World.Map.IsInInstance && staySpectating is { } current && current != spectate
            ? "Leave the arena before switching to or from JESUS TAKE THE WHEEL."
            : null;

    private void PrepareRunNow(RunScenarioParams p, int seed)
    {
        if (instance is null || !World.Map.IsInInstance || !Natives.Zone.IsActive) return;
        instance.ApplyPhase(p.Scenario.Phase);
        var player = Natives.BattleCharas.LocalPlayer;
        if (!player.Exists) return;
        World.Reseed(seed);
        staySpectating = p.WatchedRole is not null;
        World.SeatParty(p.Party.Roster(player.ClassJob, p.Scenario.Party), p.Scenario.Party);
    }

    public void Restart()
    {
        if (run is { Mode: SessionMode.Local } current) StartScenario(current.Parameters);
    }

    public void Reset() => Plugin.Framework.Run(() =>
    {
        CancelPendingStart();
        if (ActiveScenario is not null)
            instance?.ReturnPlayerIfOutsideArena();
        EndRun();
    });

    public void Leave()
    {
        // Leaving always finalizes its own log segment.
        DiagnosticLog.RotateNow();
        Plugin.Framework.Run(LeaveNow);
    }

    // Framework thread only.
    public void LeaveNow()
    {
        CancelPendingStart();
        EndRun();
        ExitInstance();
    }


    // Null once in the zone, else why not.
    private string? ZoneInNow(IZone zone, SessionMode mode, IPhase? entryPhase)
    {
        if (instance is not null)
        {
            Plugin.Log.Warning($"Game: refusing to enter {zone.Name} -- already in {instance.Zone.Name}.");
            return $"already in {instance.Zone.Name}";
        }
        instance = InstanceSession.Enter(World, zone, mode, out var refusal, entryPhase);
        if (refusal is not null) Plugin.Log.Warning($"InstanceSession: not entering {zone.Name} -- {refusal}.");
        return refusal;
    }

    // Null once the run is up, else why it was refused.
    private string? StartScenarioNow(RunScenarioParams p, int? preparedSeed = null)
    {
        if (instance is null)
        {
            Plugin.Log.Warning($"Game: refusing to start {p.Scenario.Name} -- not in a zone.");
            return "not in a zone";
        }
        if (ScenarioSession.Create(World, instance, p, out var refusal) is not { } next) return refusal;

        EndRun();
        run = next;
        staySpectating = p.WatchedRole is not null;
        run.Finished += OnRunFinished;
        World.BotDifficulty = Plugin.Config.BotDifficulty;
        World.ShowSimulatedParty = p.WatchedRole is not null || Plugin.Config.ShowSimulatedParty;
        GodMode = p.WatchedRole is null && Plugin.Config.PracticeGodMode;
        godMistakeTimes.Clear();
        BeginLearn(p, instance.Mode);
        run.FailureSettled += OnRunFailed;
        run.MechanicFailed += OnMechanicFailed;
        try
        {
            run.Start(preparedSeed);
            World.BeginLatency(instance.Mode == SessionMode.Local && p.WatchedRole is null ? Plugin.Config.SimulatedPingRttMs : 0);
        }
        catch { EndRun(); throw; }
        RunStarted?.Invoke(p, instance.Mode == SessionMode.Local);
        return null;
    }
    
    // Local only: the guidance reads the seat this client plays.
    private void BeginLearn(RunScenarioParams p, SessionMode mode)
    {
        if (!p.Learn || mode != SessionMode.Local || p.WatchedRole is not null || p.SelectedAi is not { } strat) return;
        var texts = strat < p.Scenario.AiStrats.Count ? p.Scenario.AiStrats[strat] as ILearnTexts : null;
        var guidance = World.BeginGuidance(p.Scenario.LearnTimeline, texts);
        LearnAssist = new LearnAssist(guidance, () => p.Scenario.LearnSheet, () => p.Scenario.LearnNotes, p.Scenario.LearnPacing,
            new LearnAssistOptions(Plugin.Config.LearnPauseOnNewDebuffs, Plugin.Config.LearnSlowMotion));
        Natives.UserActions.Acted += OnPlayerActed;
    }

    private void EndLearn()
    {
        LearnAssist = null;
        if (World.Guidance is null) return;
        Natives.UserActions.Acted -= OnPlayerActed;
        World.EndGuidance();
    }

    private void OnPlayerActed(PlayerAction action)
    {
        if (action.Step is PlayerActionStep.CastStarted or PlayerActionStep.Resolved) World.Guidance?.ActionUsed(action.ActionId);
    }

    private void EndRun()
    {
        CancelPause();
        EndLearn();
        Natives.ClientClock?.SetSpeed(1f);
        if (run is { } ending)
        {
            run = null;
            endedRun = ending;
            ending.Finished -= OnRunFinished;
            ending.FailureSettled -= OnRunFailed;
            ending.MechanicFailed -= OnMechanicFailed;
            ending.End();
        }
    }

    private void ExitInstance()
    {
        if (instance is null) return;
        instance.Exit();
        instance = null;
        staySpectating = null;
        InstanceExited?.Invoke();
    }

    public void Tick(float deltaSeconds)
    {
        try { TickCore(deltaSeconds); }
        catch { CancelPause(); Natives.ClientClock?.SetSpeed(1f); throw; }
    }

    private void TickCore(float deltaSeconds)
    {
        if (Plugin.Config.SuppressBgm) Natives.Bgm.Reset();
        // The native zone can go away under a live stay.
        if (instance is { IsLoaded: false })
        {
            Plugin.Log.Warning($"Game: {instance.Zone.Name} is no longer loaded; ending the stay.");
            EndRun();
            ExitInstance();
            return;
        }
        instance?.Tick(deltaSeconds);
        if (pendingStart is not null)
        {
            // The world does not tick during preparation, and the zone draws every phase's arena
            // until the entry phase's holds reach the layout.
            World.Map.ReassertLayerHolds();
            TickPreparation(deltaSeconds);
            return;
        }
        if (instance?.CatchFall() == true && run is not null)
            World.Party.Player?.Die(SimCharacterDeathExtensions.Environment, "Fell off the arena");
        if (!Paused && run is not null && LearnAssist?.ShouldPause(Events.Elapsed) == true && CanPause) Paused = true;
        if (!Paused) LearnAssist?.Tick(Events.Elapsed, deltaSeconds);
        ApplyClientClock();
        if (Paused)
        {
            World.RefreshPartyPresentation();
            if (paused) Natives.PlayerConditions.SetAfflictions(true, true);
            return;
        }
        World.Latency.Sample(deltaSeconds, Player?.LocalPose ?? default);
        if (run?.InLeadIn != true) Events.Tick(deltaSeconds * EventTimeScale);
        if (Paused) return;
        World.Tick(deltaSeconds * EventTimeScale);
        run?.Tick(deltaSeconds * EventTimeScale);
    }

    // A scenario's own fast-forward wins over Learn Mode's slow motion. Normal speed while paused,
    // outside a run and in multiplayer, where every client would need the same clock.
    private void ApplyClientClock()
    {
        var speed = run is null || Paused || Mode != SessionMode.Local ? 1f
            : MathF.Abs(World.ClockSpeed - 1f) > 0.001f ? World.ClockSpeed
            : LearnAssist?.Speed ?? 1f;
        Natives.ClientClock?.SetSpeed(speed);
    }

    // Reports the death even in godmode, so the user learns what would have killed them; only the
    // actual kill is skipped. Returns false if nothing died (already dead or godmode), so callers
    // gate their own on-death logic on it.
    public void RecordMechanicMistake(uint actionId, string explanation)
    {
        if (run?.IsOver == true) return;
        run?.RecordMistake();
        DiagnosticLog.Warn($"[Mechanic] action={actionId}: {explanation}");
        Plugin.ChatGui.Print($"[FluffySim] {explanation}");
    }

    public bool Kill(ISimPartyMember target, string cause, uint? actionId = null, ushort? statusId = null)
    {
        if (target == null) return false;
        if (target.Dead) return false;
        if (run?.IsOver == true) return false;
        if (GodMode)
        {
            var key = (target.Role, actionId, cause);
            if (godMistakeTimes.TryGetValue(key, out var previous) && Events.Elapsed - previous < 1f) return false;
            godMistakeTimes[key] = Events.Elapsed;
        }

        DiagnosticLog.Warn(
            $"[Game] Kill: {target.Role} died at ({(target as IPositioned)?.Position.X:F1},{(target as IPositioned)?.Position.Z:F1}) -- {cause}");
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[FluffySim] {DescribeName(target)} died: {cause}" });
        run?.OnDeathReported(DescribeName(target), cause);
        if (target is SimPlayer) World.Guidance?.OnPlayerDown();

        if (GodMode)
        {
            // TODO: don't kill player but indicate damage was fatal
            run?.OnDeathSpared(target.Role);
            return false;
        }
        var character = target as SimCharacter;
        var heldStatuses = character?.ActiveStatuses ?? [];
        target.OnKilled(byEnvironment: actionId == SimCharacterDeathExtensions.Environment);
        PartyMemberKilled?.Invoke(target.Role, cause, actionId, statusId);
        World.PracticeInvulnerability.Clear();
        World.PracticeAntiKnockback.Clear();
        run?.OnKilled();
        if (character != null) World.RunDeathRules(character, heldStatuses);
        return true;
    }


    // Synchronous: Plugin.Dispose runs on the framework thread during unload, and a
    // Framework.Run wrapper would never fire.
    public void Dispose()
    {
        CancelPendingStart();
        CancelPause();
        Events.ActionFailed -= CancelPause;
        EndRun();
        Events.Clear();
        instance?.Dispose();
        instance = null;
        World.Dispose();
    }
    
    private void OnRunFinished(bool clean)
    {
        World.Guidance?.OnRunFinished();
        RunFinished?.Invoke(clean);
    }

    private void OnRunFailed() => RunFailed?.Invoke();
    private void OnMechanicFailed(string reason) => MechanicFailed?.Invoke(reason);
    

    private static string DescribeName(ISimPartyMember target) => target switch
    {
        SimPlayer => "You",
        SimPartyNpc pm => pm.DisplayName,
        SimNetworkPuppet pm => pm.DisplayName,
        _ => "Character",
    };
    
    // `resolved` runs in the same deferred callback, with why it was refused, or null once done;
    // an exception counts as a refusal.
    private static void Deferred(Func<string?> action, Action<string?>? resolved)
    {
        Plugin.Framework.Run(() =>
        {
            string? refusal;
            try
            {
                refusal = action();
            }
            catch (Exception e)
            {
                Natives.Bgm.Reset();
                resolved?.Invoke($"the scenario threw {e.GetType().Name} while loading");
                throw;
            }
            resolved?.Invoke(refusal);
        });
    }
}

// A null Seed draws a fresh one on every start
// A null SelectedAi runs no strat: solo, or a peer
public sealed record RunScenarioParams(IScenario Scenario, IPartyProvider Party, int? SelectedAi, int SelectedWaymark, int? Seed = null, PartyRole? WatchedRole = null, bool Learn = false);
