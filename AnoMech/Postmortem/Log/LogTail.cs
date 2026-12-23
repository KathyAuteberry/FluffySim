using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnoMech.Postmortem.Log;

// Reads a log that another program is still writing. Each Read returns the complete lines added
// since the last one; a line still being written stays buffered until its newline arrives.
public sealed class LogTail(string path, long position = 0)
{
    private readonly List<byte> partial = [];

    public string Path { get; } = path;
    public long Position { get; private set; } = position;

    public IEnumerable<LogLine> Read()
    {
        using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        if (stream.Length < Position)
        {
            Position = 0;
            partial.Clear();
        }
        stream.Seek(Position, SeekOrigin.Begin);
        var buffer = new byte[1 << 16];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            Position += read;
            var start = 0;
            for (var i = 0; i < read; i++)
            {
                if (buffer[i] != (byte)'\n') continue;
                string text;
                if (partial.Count == 0) text = Encoding.UTF8.GetString(buffer, start, i - start);
                else
                {
                    partial.AddRange(buffer.AsSpan(start, i - start));
                    text = Encoding.UTF8.GetString(partial.ToArray());
                    partial.Clear();
                }
                start = i + 1;
                if (LogLine.TryParse(text, out var line)) yield return line;
            }
            partial.AddRange(buffer.AsSpan(start, read - start));
        }
    }
}
