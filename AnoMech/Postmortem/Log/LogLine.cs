using System;
using System.Globalization;

namespace AnoMech.Postmortem.Log;

// One line of an ACT/IINACT network log. Field 0 is the line type, field 1 the timestamp.
public readonly struct LogLine(string[] fields, DateTimeOffset time)
{
    public DateTimeOffset Time { get; } = time;
    public int Type { get; } = int.Parse(fields[0], CultureInfo.InvariantCulture);
    public int Count => fields.Length;

    public string this[int i] => i < fields.Length ? fields[i] : "";

    public uint Hex(int i) => uint.TryParse(this[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) ? v : 0;

    public int Int(int i) => int.TryParse(this[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

    public float? Float(int i) => float.TryParse(this[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    public static bool TryParse(string line, out LogLine result)
    {
        result = default;
        var fields = line.TrimEnd('\r', '\n').Split('|');
        if (fields.Length < 3 || !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out _)) return false;
        if (!DateTimeOffset.TryParse(fields[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return false;
        result = new(fields, time);
        return true;
    }
}
