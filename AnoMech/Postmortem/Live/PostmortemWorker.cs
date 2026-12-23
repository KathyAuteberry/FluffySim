using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnoMech.Postmortem.Log;

namespace AnoMech.Postmortem.Live;

// What the worker needs from the game, copied on the framework thread. Enabled is null until the
// player decides; then having a log folder is what turns it on.
public sealed record FollowRequest(bool? Enabled, string ConfiguredFolder, bool InFollowedDuty, IReadOnlyDictionary<Type, string> Strategies);

public sealed record FileAnalysis(string Path, IReadOnlyList<PullReport> Pulls, float Progress, bool Done, string? Error);

// Reads the log on its own task and only ever reads. It hands results over through `publish`, which
// must bring them to the framework thread without waiting for it.
public sealed class PostmortemWorker : IDisposable
{
    private static readonly TimeSpan LeaveGrace = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan SilentAfter = TimeSpan.FromSeconds(60);

    private readonly Func<string, LogFolder> findFolder;
    private readonly Action<PullReport> publish;
    private readonly Action<string> warn;
    private readonly TimeSpan interval;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim wake = new(0);
    private readonly Task loop;
    private volatile FollowRequest? request;
    private volatile LogStatus status = new(LogState.Starting);
    private volatile FileAnalysis? file;
    private CancellationTokenSource? fileStop;
    private Task fileTask = Task.CompletedTask;

    // Used by the loop alone.
    private FollowRequest? seen;
    private LogFolder folder = new(null, false);
    private LogFollower? follower;
    private DateTime grewAt, leftAt;

    public PostmortemWorker(Func<string, LogFolder> findFolder, Action<PullReport> publish, Action<string> warn, TimeSpan? interval = null)
    {
        this.findFolder = findFolder;
        this.publish = publish;
        this.warn = warn;
        this.interval = interval ?? TimeSpan.FromSeconds(0.5);
        loop = Task.Run(Loop);
    }

    public LogStatus Status => status;
    public FileAnalysis? File => file;

    public void Update(FollowRequest next)
    {
        if (stop.IsCancellationRequested) return;
        request = next;
        wake.Release();
    }

    public void Analyse(string path, IReadOnlyDictionary<Type, string> strategies, Func<string, bool> isMe)
    {
        if (stop.IsCancellationRequested) return;
        fileStop?.Cancel();
        fileStop = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        var ct = fileStop.Token;
        file = new(path, [], 0, false, null);
        // One file at a time: the cancelled one stops at its next line.
        fileTask = fileTask.ContinueWith(_ => ReadFile(path, strategies, isMe, ct), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    public void CloseFile()
    {
        fileStop?.Cancel();
        file = null;
    }

    public void Dispose()
    {
        stop.Cancel();
        // The plugin's code must not still be running when it is unloaded. Neither task waits for the
        // framework thread, so waiting on it can't deadlock.
        try { Task.WaitAll([loop, fileTask], TimeSpan.FromSeconds(3)); }
        catch (AggregateException) { }
    }

    private async Task Loop()
    {
        var ct = stop.Token;
        string? lastError = null;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await wake.WaitAsync(follower == null ? Timeout.InfiniteTimeSpan : interval, ct).ConfigureAwait(false);
                if (request is not { } now) continue;
                Step(now, ct);
                lastError = null;
            }
            catch (OperationCanceledException) { return; }
            catch (Exception e)
            {
                // The log was deleted; look for the current one on the next poll.
                if (e is FileNotFoundException && follower != null) follower = Follow(request!, folder.Path!);
                if (e.Message != lastError) warn($"Reading the log failed: {e}");
                lastError = e.Message;
                status = new(LogState.Failed, folder.Path);
            }
        }
    }

    private void Step(FollowRequest now, CancellationToken ct)
    {
        if (!ReferenceEquals(now, seen))
        {
            var before = folder.Path;
            folder = findFolder(now.ConfiguredFolder);
            if (folder.Path != before) follower = null;
            if (seen is { InFollowedDuty: true } && !now.InFollowedDuty) leftAt = DateTime.UtcNow;
            seen = now;
        }
        if (now.Enabled == false || folder.Path is not { } path)
        {
            follower = null;
            status = new(now.Enabled == false ? LogState.Off : LogState.NoFolder, folder.Path);
            return;
        }
        // The last pull may still be on its way when the player leaves right after it.
        if (!now.InFollowedDuty && (follower == null || DateTime.UtcNow - leftAt > LeaveGrace))
        {
            follower = null;
            status = new(folder.WritingOff ? LogState.WritingOff : LogState.Idle, path);
            return;
        }
        if (follower == null)
        {
            follower = Follow(now, path);
            grewAt = DateTime.UtcNow;
        }
        foreach (var report in follower.Poll(ct)) publish(report);
        if (follower.Grew) grewAt = DateTime.UtcNow;
        status = new(follower.File != null && DateTime.UtcNow - grewAt < SilentAfter ? LogState.Following
            : folder.WritingOff ? LogState.WritingOff
            : follower.File == null ? LogState.NoLog : LogState.Silent, path);
    }

    private LogFollower Follow(FollowRequest now, string path) => new(path, new PullFeed(now.Strategies.GetValueOrDefault, warn: warn), warn);

    private void ReadFile(string path, IReadOnlyDictionary<Type, string> strategies, Func<string, bool> isMe, CancellationToken ct)
    {
        var pulls = new List<PullReport>();
        void Show(float progress, bool done, string? error = null)
        {
            if (!ct.IsCancellationRequested) file = new(path, pulls.ToArray(), progress, done, error);
        }
        try
        {
            var feed = new PullFeed(strategies.GetValueOrDefault, isMe, warn);
            var tail = new LogTail(path);
            var size = Math.Max(1, new FileInfo(path).Length);
            var shown = 0L;
            foreach (var line in tail.Read())
            {
                ct.ThrowIfCancellationRequested();
                PullReport? report = null;
                try { report = feed.Feed(line); }
                catch (Exception e) { warn($"Skipped a log line of type {line.Type}: {e.Message}"); }
                if (report != null) pulls.Add(report);
                else if (tail.Position - shown < size / 50) continue;
                shown = tail.Position;
                Show(Math.Min(1f, (float)tail.Position / size), false);
            }
            if (feed.Finish() is { } last) pulls.Add(last);
            Show(1, true);
        }
        catch (OperationCanceledException) { }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { Show(0, true, "File not found."); }
        catch (Exception e)
        {
            warn($"Reading {System.IO.Path.GetFileName(path)} failed: {e}");
            Show(0, true, "The file could not be read. The Dalamud log has the error.");
        }
    }
}
