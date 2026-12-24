using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AnoMech.Postmortem.Log;

namespace AnoMech.Postmortem.Live;

// Where to begin in a log that is already being written. The zone, the party and who is present are
// logged only when they change, so those lines are picked out from the last zone change on; full
// reading starts after the last finished pull, which includes a pull still running.
public sealed record LogStart(string File, long Position, IReadOnlyList<LogLine> Context)
{
    private const int Chunk = 1 << 20;

    // Logs are oldest first. One begun after midnight may not repeat the zone; then reading starts
    // in the one before, and the follower moves on from there.
    public static LogStart Find(IReadOnlyList<string> logs)
    {
        for (var i = logs.Count - 1; i >= Math.Max(0, logs.Count - 2); i--)
        {
            if (LastLine(logs[i], "01|"u8, long.MaxValue) is not (>= 0 and var zone)) continue;
            var context = new List<LogLine>();
            if (LastLine(logs[i], "11|"u8, zone) is >= 0 and var party && LogLine.TryParse(Lines(logs[i], party).First().Text, out var members)) context.Add(members);
            return new(logs[i], Scan(logs[i], zone, context), context);
        }
        return new(logs[^1], new FileInfo(logs[^1]).Length, []);
    }

    // Adds the context up to the last moment no pull was running, and returns where that is.
    private static long Scan(string path, long from, List<LogLine> context)
    {
        var reader = new PullReader(Analyzer.Follows);
        var resume = from;
        var pending = new List<LogLine>();
        foreach (var (text, end) in Lines(path, from))
        {
            if (!LogLine.TryParse(text, out var line)) continue;
            reader.Feed(line);
            pending.Add(line);
            // A running pull is read in full instead, from the line that opened it.
            if (reader.Current != null) continue;
            context.AddRange(pending);
            pending.Clear();
            resume = end;
        }
        return resume;
    }

    // The complete lines that carry context, with the offset each one ends at.
    private static IEnumerable<(string Text, long End)> Lines(string path, long from)
    {
        using var stream = Open(path);
        stream.Seek(from, SeekOrigin.Begin);
        var buffer = new byte[Chunk];
        var filled = 0;
        var at = from;
        int read;
        while ((read = stream.Read(buffer, filled, buffer.Length - filled)) > 0)
        {
            filled += read;
            var start = 0;
            int length;
            while ((length = buffer.AsSpan(start, filled - start).IndexOf((byte)'\n')) >= 0)
            {
                if (IsContext(buffer.AsSpan(start, length))) yield return (Encoding.UTF8.GetString(buffer, start, length), at + start + length + 1);
                start += length + 1;
            }
            at += start;
            filled -= start;
            Array.Copy(buffer, start, buffer, 0, filled);
            if (filled == buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
        }
    }

    private static bool IsContext(ReadOnlySpan<byte> line)
        => line.StartsWith("01|"u8) || line.StartsWith("02|"u8) || line.StartsWith("03|"u8) || line.StartsWith("11|"u8) || line.StartsWith("33|"u8) || line.StartsWith("260|"u8);

    // Offset of the last line before `before` that starts with the prefix, or -1. Searches backwards.
    private static long LastLine(string path, ReadOnlySpan<byte> prefix, long before)
    {
        using var stream = Open(path);
        var end = Math.Min(stream.Length, before);
        var buffer = new byte[Chunk];
        while (end > 0)
        {
            var begin = Math.Max(0, end - buffer.Length);
            stream.Seek(begin, SeekOrigin.Begin);
            var chunk = buffer.AsSpan(0, stream.ReadAtLeast(buffer.AsSpan(0, (int)(end - begin)), (int)(end - begin), throwOnEndOfStream: false));
            for (var search = chunk; ;)
            {
                var i = search.LastIndexOf(prefix);
                if (i < 0) break;
                if (i > 0 ? search[i - 1] == (byte)'\n' : begin == 0) return begin + i;
                search = search[..(i + prefix.Length - 1)];
            }
            if (begin == 0) break;
            // Overlap, so a line start split between two chunks is seen whole.
            end = begin + prefix.Length;
        }
        return -1;
    }

    private static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1);
}
