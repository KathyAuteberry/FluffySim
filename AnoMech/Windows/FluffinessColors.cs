using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Stats;

namespace AnoMech.Windows;

internal static class FluffinessColors
{
    // FFLogs' colours on a scale of our own. Its grey 666666, blue 0070FF and purple A335EE are too dark
    // for small text on a dark window and are lightened here.
    public static readonly IReadOnlyList<(int From, Vector4 Color)> Scale =
    [
        (0, Rgb(0x8C8C8C)), (900, Rgb(0x1EFF00)), (1000, Rgb(0x3388FF)), (1100, Rgb(0xB35CF2)),
        (1200, Rgb(0xFF8000)), (1300, Rgb(0xE268A8)), (1400, Rgb(0xE5CC80)),
    ];

    // Null while provisional: a newcomer must not look bad, or good, by colour.
    public static Vector4? Of(Rating rating) => rating.Settled ? Scale.Last(s => rating.Value >= s.From).Color : null;

    private static Vector4 Rgb(uint hex) => new(((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f, 1);
}
