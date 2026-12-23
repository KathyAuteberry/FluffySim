using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using AnoMech.Postmortem.Log;

namespace AnoMech.Postmortem.Live;

// Follows the newest log in a folder from one Poll to the next.
public sealed class LogFollower(string folder, PullFeed feed, Action<string>? warn = null)
{
    private LogTail? tail;

    public string? File => tail?.Path;

    // Whether the last poll found anything new.
    public bool Grew { get; private set; }

    public IEnumerable<PullReport> Poll(CancellationToken ct)
    {
        Grew = false;
        if (tail == null)
        {
            if (LogFolder.Logs(folder) is not { Count: > 0 } logs) yield break;
            var start = LogStart.Find(logs);
            foreach (var line in start.Context) Take(line, l => feed.Prime(l));
            tail = new(start.File, start.Position);
        }
        while (true)
        {
            var before = tail.Position;
            foreach (var line in tail.Read())
            {
                ct.ThrowIfCancellationRequested();
                PullReport? report = null;
                Take(line, l => report = feed.Feed(l));
                if (report != null) yield return report;
            }
            if (tail.Position != before)
            {
                Grew = true;
                continue;
            }
            // Only move on once the old log has nothing left.
            if (LogFolder.Logs(folder).SkipWhile(p => p != tail.Path).Skip(1).FirstOrDefault() is not { } next) yield break;
            tail = new(next);
        }
    }

    // A line this reader can't digest must not stop the rest of the log.
    private void Take(LogLine line, Action<LogLine> take)
    {
        try { take(line); }
        catch (Exception e) { warn?.Invoke($"Skipped a log line of type {line.Type}: {e.Message}"); }
    }
}
