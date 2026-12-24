using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Log;

namespace AnoMech.Postmortem.Stats;

// Others counts the pulls each character that isn't the player's recorded.
public sealed record ImportProgress(string File, float Done, bool Finished, int Added, int Updated, int Removed, IReadOnlyDictionary<string, int> Others, string? Error = null);

// Goes through a folder of older logs and adds the pulls that aren't on record yet. The ones that
// are get today's verdict; corrections stay. Simulated pulls an earlier version took in are removed.
public sealed class LogImport(RecordStore store, string judgedBy, Action<string> warn) : IDisposable
{
    private CancellationTokenSource? stop;
    private Task task = Task.CompletedTask;
    private volatile ImportProgress? progress;

    public ImportProgress? Progress => progress;
    public bool Running => !task.IsCompleted;

    public void Start(string folder, IReadOnlyDictionary<Type, string> strategies)
    {
        if (Running) return;
        stop?.Dispose();
        stop = new();
        var ct = stop.Token;
        progress = new("", 0, false, 0, 0, 0, new Dictionary<string, int>());
        task = Task.Factory.StartNew(() => Run(folder, strategies, ct), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public void Cancel() => stop?.Cancel();

    public Task Completion => task;

    public void Dispose()
    {
        stop?.Cancel();
        try { task.Wait(TimeSpan.FromSeconds(3)); }
        catch (AggregateException) { }
        stop?.Dispose();
    }

    private void Run(string folder, IReadOnlyDictionary<Type, string> strategies, CancellationToken ct)
    {
        // The game is running next to this.
        Thread.CurrentThread.Priority = ThreadPriority.Lowest;
        int added = 0, updated = 0, removed = 0;
        var others = new Dictionary<string, int>();
        var name = "";
        void Show(float done, bool finished, string? error = null) => progress = new(name, done, finished, added, updated, removed, new Dictionary<string, int>(others), error);
        void Drop(Pull pull)
        {
            if (store.Change(b => b.Remove(pull.Start, pull.Territory)).GetAwaiter().GetResult()) removed++;
        }
        void Take(PullReport report)
        {
            if (PullFacts.Of(report) is not { } facts) return;
            var taken = store.Change(b => b.Take(facts, judgedBy)).GetAwaiter().GetResult();
            if (taken == Taken.Added) added++;
            if (taken == Taken.Updated) updated++;
            if (taken == Taken.NotMine && facts.Party.FirstOrDefault(s => s.EntityId == facts.Recorder) is { World: not "" } seat)
                others[$"{seat.Name}@{seat.World}"] = others.GetValueOrDefault($"{seat.Name}@{seat.World}") + 1;
        }
        try
        {
            var logs = LogFolder.Logs(folder).Select(p => (Path: p, Size: new FileInfo(p).Length)).ToList();
            var all = Math.Max(1, logs.Sum(l => l.Size));
            var before = 0L;
            foreach (var log in logs)
            {
                name = Path.GetFileName(log.Path);
                try
                {
                    var feed = new PullFeed(strategies.GetValueOrDefault, warn: warn, simulated: Drop);
                    var tail = new LogTail(log.Path);
                    var shown = -1L;
                    foreach (var line in tail.Read())
                    {
                        ct.ThrowIfCancellationRequested();
                        PullReport? report = null;
                        try { report = feed.Feed(line); }
                        catch (Exception e) { warn($"Skipped a log line of type {line.Type}: {e.Message}"); }
                        if (report != null) Take(report);
                        if (tail.Position == shown) continue;
                        shown = tail.Position;
                        Show((float)(before + shown) / all, false);
                    }
                    // A log still being written may end in the middle of a pull; the live review takes that one.
                }
                catch (IOException e) { warn($"Skipped {name}: {e.Message}"); }
                before += log.Size;
            }
            Show(1, true);
        }
        catch (OperationCanceledException) { Show(0, true, "Stopped. What was read so far is kept."); }
        catch (Exception e)
        {
            warn($"Reading older logs failed: {e}");
            Show(0, true, "The logs could not be read. The Dalamud log has the error.");
        }
    }
}
