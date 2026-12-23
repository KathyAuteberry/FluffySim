using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AnoMech.Postmortem.Live;

// WritingOff: IINACT is set up but told not to write a log, so the folder will stay silent.
public sealed record LogFolder(string? Path, bool WritingOff)
{
    private const string Pattern = "Network_*.log";

    // A folder the player typed in wins outright: falling back would hide a typo behind an old log.
    public static LogFolder Find(string configured, string? iinactConfig, string documents)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return new(Existing(configured.Trim()), false);
        var (folder, writes) = Iinact(iinactConfig);
        return new(Existing(folder) ?? Existing(documents.Length == 0 ? null : System.IO.Path.Combine(documents, "IINACT")), !writes);
    }

    // Oldest first. The date in the name decides: Windows doesn't update the listed write time of a
    // file that is still held open.
    public static List<string> Logs(string folder)
        => Directory.EnumerateFiles(folder, Pattern).OrderBy(Day).ThenBy(System.IO.Path.GetFileName, StringComparer.Ordinal).ToList();

    private static DateTime Day(string path)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        return DateTime.TryParseExact(name[(name.LastIndexOf('_') + 1)..], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : DateTime.MinValue;
    }

    private static string? Existing(string? folder) => !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) ? folder : null;

    private static (string? Folder, bool Writes) Iinact(string? path)
    {
        try
        {
            if (path == null || !File.Exists(path)) return (null, true);
            var json = JObject.Parse(File.ReadAllText(path));
            return ((string?)json["LogFilePath"], (bool?)json["WriteLogFile"] ?? true);
        }
        catch (Exception) { return (null, true); }
    }
}
