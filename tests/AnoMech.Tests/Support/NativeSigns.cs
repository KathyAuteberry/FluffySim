using System.Globalization;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

// The game's own party signs the fake client holds now, replayed from the sign packets it received.
internal static class NativeSigns
{
    private const string Marking = "0x1F6";

    public static IReadOnlyDictionary<Sign, uint> Current() => Current(((FakeBattleCharas)Natives.BattleCharas).Timeline);

    public static IReadOnlyDictionary<Sign, uint> Current(SimTimeline timeline)
    {
        var signs = new Dictionary<Sign, uint>();
        foreach (var row in timeline.Rows)
        {
            if (row["kind"] != "ac_target" || row["id"] != Marking) continue;
            var first = row["p"].Split(',')[0];
            var sign = (Sign)(first.Length == 0 ? 0 : uint.Parse(first[2..], NumberStyles.HexNumber));
            if (row["target"].Length == 0) signs.Remove(sign);
            else signs[sign] = uint.Parse(row["target"], NumberStyles.HexNumber);
        }
        return signs;
    }
}
