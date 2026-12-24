using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Postmortem.Stats;

public static class RecordText
{
    public static string Day(DateTimeOffset t) => t.LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Percent(double share) => string.Create(CultureInfo.InvariantCulture, $"{share * 100:F0}%");
    public static string Count(int n, string one) => n == 1 ? $"1 {one}" : $"{n} {one}s";

    public static IEnumerable<string> Lines(PersonStats s, Func<uint, string> duty)
    {
        var t = s.Total;
        if (t.Pulls == 0)
        {
            yield return $"{s.Name}: no pulls on record.";
            yield break;
        }
        yield return $"{s.Name}: {Summary(t, s.Me ? "" : " together")}, {Day(t.First)}{(Day(t.First) == Day(t.Last) ? "" : $" to {Day(t.Last)}")}.";
        yield return Blame(s);
        yield return Compared(s);
        if (t.Mechanics.Count > 0) yield return $"Mechanics: {string.Join(", ", t.Mechanics.Take(4).Select(m => $"{m.Mechanic} {m.Times}x (last {Day(m.Last)})"))}{(t.Mechanics.Count > 4 ? ", ..." : "")}.";
        if (s.Duties.Count > 1)
            foreach (var (territory, d) in s.Duties) yield return $"{duty(territory)}: {Summary(d, "")}, {d.BlamedFor} blamed on {(s.Me ? "you" : "them")}.";
    }

    public static string Summary(Tally t, string together) => $"{Count(t.Pulls, "pull")}{together} ({Count(t.Wipes, "wipe")}, {Count(t.Clears, "clear")})";

    public static string Blame(PersonStats s)
    {
        var t = s.Total;
        if (t.BlamedFor == 0) return $"No wipe is blamed on {(s.Me ? "you" : "them")}.";
        var how = t.Shared == 0 ? "" : t.Alone == 0 ? ", shared with others" : $": {t.Alone} alone, {t.Shared} shared";
        var sure = new[] { (t.Certain, "certain"), (t.Likely, "likely"), (t.Corrected, "set by you") }.Where(x => x.Item1 > 0).Select(x => $"{x.Item1} {x.Item2}");
        return $"Blamed for {t.BlamedFor} of the {Count(t.Wipes, "wipe")}{how} ({string.Join(", ", sure)}).";
    }

    public static string Compared(PersonStats s)
    {
        var t = s.Total;
        if (!s.Enough) return $"Too few pulls for a percentage.{(s.Me ? "" : $" You are blamed for {s.Mine} of the same pulls.")}";
        var others = s.Others is { } share ? $" Average of everyone else on record: {Percent(share)}." : "";
        return $"That is {Percent((double)t.BlamedFor / t.Pulls)} of {t.Pulls} pulls.{(s.Me ? "" : $" You in the same pulls: {Percent((double)s.Mine / t.Pulls)}.")}{others}";
    }
}
