using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;

namespace AnoMech.Capture;

// The FluffySimWeb capture commands:
//   /fluffysim dump <scenario> [strat number]  in an inn: runs the scenario start to finish with
//                                              bots in every seat and captures the client.
//   /fluffysim dump stop                       ends a dump early.
//   /fluffysim record start [label]            captures until stop, e.g. over a Duty Recorder
//   /fluffysim record stop                     replay of the real fight.
//   /fluffysim replay <scenario> [strat=N] [seed=N] [cam=yaw,pitch,dist] [pose=px,py,pz,lx,ly,lz]
//                                              runs the scenario like a dump but captures nothing,
//                                              so the run can be recorded on screen; cam holds one
//                                              camera angle, pose parks the camera at a free pose,
//                                              for the whole run.
internal sealed class CaptureCommands : IDisposable
{
    // The run's ending effects still play after its status settles.
    private const double TailSeconds = 4;
    private const double DumpLimitSeconds = 30 * 60;
    private const int DumpSeed = 7;

    private readonly RunController runs;
    private readonly Game game;
    private ClientCapture? capture;
    private bool dumping;
    private bool dumpStarted;
    private double? endedAt;

    private bool replaying;
    private bool replayStarted;
    private bool cameraLocked;
    private float[]? pendingCam;
    private CameraLock? camLock;
    // A free camera pose (position + look-at point) wins over the orbit-angle lock.
    private float[]? pendingPose;
    private FreeCamera? freeCam;
    private readonly Stopwatch replayClock = new();

    public CaptureCommands(RunController runs, Game game)
    {
        this.runs = runs;
        this.game = game;
    }

    // args: what followed "dump" or "record".
    public void Dump(string args)
    {
        if (args.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            if (!dumping) { Print("No dump is running."); return; }
            Finish("stopped");
            return;
        }
        if (capture != null) { Print("A capture is already running; stop it first."); return; }
        if (!ZoneControl.IsInInn()) { Print("Dumps run only in an inn room."); return; }
        if (game.Status != SessionStatus.Offline) { Print("Leave the current run first."); return; }

        var (query, strat) = SplitStrat(args.Trim());
        if (Find(query) is not { } scenario) return;
        if (strat >= scenario.AiStrats.Count) { Print($"{scenario.DisplayName()} has strats 1–{scenario.AiStrats.Count}."); return; }

        var watched = PartyPresets.SkipRoleForJob(Natives.BattleCharas.LocalPlayer.ClassJob);
        var selection = new ScenarioSelection(scenario, strat, 0, DumpSeed, null, watched);
        if (runs.StartRefusal(selection, solo: false) is { } refusal) { Print(refusal); return; }

        capture = new ClientCapture("dump", scenario.DisplayName(), new Dictionary<string, object?>
        {
            ["scenario"] = scenario.FullName(),
            ["scenarioType"] = scenario.GetType().FullName,
            ["strat"] = scenario.AiStrats[strat].Name,
            ["seed"] = DumpSeed,
            ["zoneTerritory"] = scenario.Phase.Zone.TerritoryId,
        });
        dumping = true;
        dumpStarted = false;
        endedAt = null;
        runs.Start(selection, solo: false);
        Print($"Dumping {scenario.DisplayName()} ({scenario.AiStrats[strat].Name}). Bots play every seat; \"/fluffysim dump stop\" ends it early.");
    }

    // args: what followed "replay". Runs the scenario like a dump but captures nothing, holding
    // the camera at one angle so a recording can be paired with the web build's.
    public void Replay(string args)
    {
        if (args.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            if (!replaying) { Print("No replay is running."); return; }
            Finish("stopped");
            return;
        }
        if (capture != null || replaying) { Print("A capture or replay is already running; stop it first."); return; }
        if (!ZoneControl.IsInInn()) { Print("Replays run only in an inn room."); return; }
        if (game.Status != SessionStatus.Offline) { Print("Leave the current run first."); return; }

        int? strat = null, seed = null;
        float[]? cam = null;
        float[]? pose = null;
        var words = new List<string>();
        foreach (var tok in args.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (tok.StartsWith("strat=", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(tok[6..], out var s) || s < 1) { Print("strat= must be a number from 1."); return; }
                strat = s - 1;
                continue;
            }
            if (tok.StartsWith("seed=", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(tok[5..], out var sd)) { Print("seed= must be a number."); return; }
                seed = sd;
                continue;
            }
            if (tok.StartsWith("cam=", StringComparison.OrdinalIgnoreCase))
            {
                var parts = tok[4..].Split(',');
                if (parts.Length != 3 || !TryNumber(parts[0], out var y) || !TryNumber(parts[1], out var p) || !TryNumber(parts[2], out var d))
                { Print("cam= must be yaw,pitch,distance in degrees, degrees, metres."); return; }
                cam = [y, p, d];
                continue;
            }
            if (tok.StartsWith("pose=", StringComparison.OrdinalIgnoreCase))
            {
                var parts = tok[5..].Split(',');
                if (parts.Length != 6 || !TryNumber(parts[0], out var px) || !TryNumber(parts[1], out var py) || !TryNumber(parts[2], out var pz)
                    || !TryNumber(parts[3], out var lx) || !TryNumber(parts[4], out var ly) || !TryNumber(parts[5], out var lz))
                { Print("pose= must be cameraX,cameraY,cameraZ,lookAtX,lookAtY,lookAtZ in metres."); return; }
                pose = [px, py, pz, lx, ly, lz];
                continue;
            }
            words.Add(tok);
        }
        var query = string.Join(' ', words);
        if (query.Length == 0) { Print("Usage: /fluffysim replay <scenario> [strat=N] [seed=N] [cam=yaw,pitch,dist] [pose=px,py,pz,lx,ly,lz]"); return; }
        if (Find(query) is not { } scenario) return;
        var stratIndex = strat ?? 0;
        if (stratIndex >= scenario.AiStrats.Count) { Print($"{scenario.DisplayName()} has strats 1–{scenario.AiStrats.Count}."); return; }

        var watched = PartyPresets.SkipRoleForJob(Natives.BattleCharas.LocalPlayer.ClassJob);
        var selection = new ScenarioSelection(scenario, stratIndex, 0, seed ?? DumpSeed, null, watched);
        if (runs.StartRefusal(selection, solo: false) is { } refusal) { Print(refusal); return; }

        replaying = true;
        replayStarted = false;
        cameraLocked = false;
        pendingCam = cam;
        camLock = null;
        pendingPose = pose;
        freeCam = null;
        endedAt = null;
        replayClock.Restart();
        runs.Start(selection, solo: false);
        var camText = pose != null
            ? FormattableString.Invariant($" Camera parked at ({pose[0]:F1}, {pose[1]:F1}, {pose[2]:F1}) looking at ({pose[3]:F1}, {pose[4]:F1}, {pose[5]:F1}).")
            : cam == null ? "" : FormattableString.Invariant($" Camera held at yaw {cam[0]:F0}°, pitch {cam[1]:F0}°, {cam[2]:F1} m.");
        Print($"Replaying {scenario.DisplayName()} ({scenario.AiStrats[stratIndex].Name}), seed {seed ?? DumpSeed}. Bots play every seat; \"/fluffysim replay stop\" ends it.{camText}");
    }

    public void Record(string args)
    {
        var parts = args.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        switch (parts.FirstOrDefault()?.ToLowerInvariant())
        {
            case "start":
                if (capture != null) { Print("A capture is already running; stop it first."); return; }
                var label = parts.Length > 1 ? parts[1] : "record";
                capture = new ClientCapture("record", label, new Dictionary<string, object?>());
                Print("Recording what the client shows. Play the Duty Recorder replay (or the fight), then \"/fluffysim record stop\".");
                break;
            case "stop":
                if (capture == null || dumping) { Print("No recording is running."); return; }
                Finish("stopped");
                break;
            default:
                Print("Usage: /fluffysim record start [label] | /fluffysim record stop");
                break;
        }
    }

    public void Tick()
    {
        if (capture == null && !replaying) return;
        try
        {
            if (replaying)
            {
                camLock?.Tick();
                WatchReplay();
                return;
            }
            capture!.Tick(dumping && game.Status >= SessionStatus.Running ? game.World.Events.Elapsed : null);
            if (dumping) WatchDump();
        }
        catch (Exception e)
        {
            DiagnosticLog.Warn($"[Capture] {e}");
            Finish($"failed: {e.Message}");
        }
    }

    private void WatchReplay()
    {
        var status = game.Status;
        if (!replayStarted && status >= SessionStatus.Running) replayStarted = true;
        // The lock waits for the run to be running so the spectator camera is already set up.
        if (replayStarted && !cameraLocked)
        {
            if (pendingPose is { } pose)
            {
                freeCam ??= new FreeCamera();
                if (freeCam.Begin(new(pose[0], pose[1], pose[2]), new(pose[3], pose[4], pose[5])))
                { cameraLocked = true; pendingPose = null; }
            }
            else if (pendingCam is { } cam)
            {
                camLock ??= new CameraLock();
                if (camLock.Begin(cam[0], cam[1], cam[2])) { cameraLocked = true; pendingCam = null; }
            }
        }
        var elapsed = replayClock.Elapsed.TotalSeconds;
        if (elapsed > DumpLimitSeconds) { Finish("time limit"); return; }
        if (!replayStarted)
        {
            if (status == SessionStatus.Offline && !game.IsPreparingScenario && runs.StartWaitingOn == null && elapsed > 60)
                Finish("the run never started");
            return;
        }
        var ended = status is SessionStatus.Succeeded or SessionStatus.CompletedFailed or SessionStatus.CompletedWithMistake
            or SessionStatus.Frozen or SessionStatus.Offline or SessionStatus.InZone;
        if (!ended) return;
        endedAt ??= elapsed;
        if (elapsed - endedAt >= TailSeconds) Finish(status.ToString());
    }

    private void WatchDump()
    {
        var status = game.Status;
        if (status >= SessionStatus.Running) dumpStarted = true;
        if (capture!.Elapsed > DumpLimitSeconds) { Finish("time limit"); return; }
        if (!dumpStarted)
        {
            if (status == SessionStatus.Offline && !game.IsPreparingScenario && runs.StartWaitingOn == null && capture.Elapsed > 60)
                Finish("the run never started");
            return;
        }
        var ended = status is SessionStatus.Succeeded or SessionStatus.CompletedFailed or SessionStatus.CompletedWithMistake
            or SessionStatus.Frozen or SessionStatus.Offline or SessionStatus.InZone;
        if (!ended) return;
        endedAt ??= capture.Elapsed;
        if (capture.Elapsed - endedAt >= TailSeconds) Finish(status.ToString());
    }

    private void Finish(string outcome)
    {
        var finished = capture;
        capture = null;
        var wasDumping = dumping;
        dumping = false;
        var wasReplaying = replaying;
        replaying = false;
        if (camLock != null) { camLock.Dispose(); camLock = null; }
        if (freeCam != null) { freeCam.Dispose(); freeCam = null; }
        pendingCam = null;
        pendingPose = null;
        cameraLocked = false;
        if (wasReplaying && finished == null)
        {
            if (game.World.Map.IsInInstance) runs.Leave();
            Print($"Replay {outcome}.");
            return;
        }
        if (finished == null) return;
        finished.Note($"end: {outcome}");
        finished.Dispose();
        if (wasDumping && game.World.Map.IsInInstance) runs.Leave();
        Print($"Capture {outcome}: {finished.Lines} lines, {finished.Files} files → {finished.Path}");
    }

    // The same text goes into the web page's URL, so a decimal comma from the system locale must not get in.
    private static bool TryNumber(string text, out float value)
        => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    public void PrintCam()
    {
        Print(CameraLock.Describe());
        Print(FreeCamera.DescribePose());
    }

    private IScenario? Find(string query)
    {
        if (query.Length == 0) { Print("Usage: /fluffysim dump <scenario> [strat number]"); return null; }
        var all = game.Catalog.Scenarios;
        var exact = all.Where(s => s.FullName().Equals(query, StringComparison.OrdinalIgnoreCase)
                                   || s.GetType().Name.Equals(query, StringComparison.OrdinalIgnoreCase)).ToList();
        var matches = exact.Count > 0 ? exact
            : all.Where(s => s.FullName().Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        // A FluffySim Native scenario and its upstream original share a name; the native one is the maintained one.
        if (matches.Count > 1 && matches.Count(s => s.Phase.Zone.IsFluffySimNative) == 1) matches = matches.Where(s => s.Phase.Zone.IsFluffySimNative).ToList();
        if (matches.Count == 1) return matches[0];
        if (matches.Count == 0) Print($"No scenario matches \"{query}\".");
        else Print($"\"{query}\" matches {matches.Count}: {string.Join("; ", matches.Take(8).Select(s => s.FullName()))}");
        return null;
    }

    // A trailing number picks the strat, counted from 1 as the menu lists them.
    private static (string Query, int Strat) SplitStrat(string args)
    {
        var last = args.LastIndexOf(' ');
        return last > 0 && int.TryParse(args[(last + 1)..], out var n) && n >= 1 ? (args[..last].Trim(), n - 1) : (args, 0);
    }

    private static void Print(string text) => Plugin.ChatGui.Print($"FluffySim: {text}");

    public void Dispose()
    {
        if (capture != null || replaying) Finish("plugin unloaded");
    }
}
