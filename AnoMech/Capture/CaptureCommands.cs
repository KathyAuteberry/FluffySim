using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;

namespace AnoMech.Capture;

// The two FluffySimWeb capture commands:
//   /fluffysim dump <scenario> [strat number]  in an inn: runs the scenario start to finish with
//                                              bots in every seat and captures the client.
//   /fluffysim dump stop                       ends a dump early.
//   /fluffysim record start [label]            captures until stop, e.g. over a Duty Recorder
//   /fluffysim record stop                     replay of the real fight.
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
        if (capture == null) return;
        try
        {
            capture.Tick(dumping && game.Status >= SessionStatus.Running ? game.World.Events.Elapsed : null);
            if (dumping) WatchDump();
        }
        catch (Exception e)
        {
            DiagnosticLog.Warn($"[Capture] {e}");
            Finish($"failed: {e.Message}");
        }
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
        if (finished == null) return;
        finished.Note($"end: {outcome}");
        finished.Dispose();
        if (wasDumping && game.World.Map.IsInInstance) runs.Leave();
        Print($"Capture {outcome}: {finished.Lines} lines, {finished.Files} files → {finished.Path}");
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
        if (capture != null) Finish("plugin unloaded");
    }
}
