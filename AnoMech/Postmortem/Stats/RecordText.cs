using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Postmortem.Stats;

public static class RecordText
{
    public static string Day(DateTimeOffset t) => t.LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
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
        yield return Fluffiness(s.Rating);
        if (t.Mechanics.Count > 0) yield return $"Mechanics: {string.Join(", ", t.Mechanics.Take(4).Select(m => $"{m.Mechanic} {m.Times}x (last {Day(m.Last)})"))}{(t.Mechanics.Count > 4 ? ", ..." : "")}.";
        if (s.Duties.Count > 1)
            foreach (var d in s.Duties) yield return $"{duty(d.Territory)}: Fluffiness {Number(d.Rating)}, {Summary(d.Tally, "")}, {d.Tally.BlamedFor} blamed on {(s.Me ? "you" : "them")}.";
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

    public static string Number(Rating r) => r.Settled ? $"{r.Value}" : $"{r.Value}?";

    public static string Fluffiness(Rating r)
        => $"Fluffiness {Number(r)}{(r.Settled ? "" : $", provisional after {Count(r.Pulls, "pull")}")}. It says how reliably somebody gets through mechanics: {Rating.Average} is the average of everyone on record, and higher is better.";

    // The two numbers a rating is made of.
    public static string Behind(PersonStats s) => string.Create(CultureInfo.InvariantCulture,
        $"Behind that number: somebody average would have been blamed {s.Rating.Expected:F1} times after getting as far in the same pulls. {(s.Me ? "You were" : "They were")} {s.Rating.Blame:F1} times. Newer pulls count more, a likely verdict counts half, shared blame is split, and a one-pull clear counts one and a half times.");
}
