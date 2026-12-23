using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Postmortem;

public static class ReportText
{
    public static string Clock(double t) => string.Create(CultureInfo.InvariantCulture, $"{(int)t / 60}:{(int)t % 60:00}");

    public static string Number(int n) => n.ToString("N0", CultureInfo.InvariantCulture);

    public static IEnumerable<string> Lines(Verdict v)
    {
        var pull = v.Pull;
        yield return $"Pull {pull.Index} · {pull.Start.LocalDateTime:HH:mm} · {Clock(pull.WipeAt ?? pull.Length)} · {pull.Outcome.ToString().ToLowerInvariant()}";
        if (pull.Outcome == Outcome.Clear) yield break;
        if (v.Cause is { } cause)
        {
            yield return $"Cause: {Line(cause)}";
            if (cause.Detail != "") yield return $"  {cause.Detail}";
            foreach (var e in cause.Evidence) yield return $"  · {Clock(e.T)} {e.Text}";
            foreach (var f in v.Chain.Skip(1)) yield return $"  → {Line(f)}";
            if (v.Aftermath != "") yield return $"  → {v.Aftermath}";
        }
        else if (v.FirstDeathReason is { Kind: DeathKind.GaveUp } fall) yield return $"Not sure what caused this. The party dropped off the arena from {Clock(fall.Death.T)} on, before any attack had killed someone.";
        else if (v.FirstDeathReason is { Kind: DeathKind.Enrage } enrage) yield return $"{enrage.Text}.";
        else if (v.FirstDeathReason is { } reason) yield return $"Not sure what caused this. First death: {reason.Text}.";
        else if (v.FirstDeath is { } death) yield return $"Not sure what caused this. First death: {pull.NameOf(death.Victim)} at {Clock(death.T)}.";
        else yield return "Not sure what caused this, and nobody died before the wipe.";
        if (v.Suspect is { } s) yield return $"May have started earlier: {Line(s)}";
        foreach (var f in v.Others) yield return $"Also: {Line(f)}";
    }

    private static string Line(Finding f) => $"{Clock(f.T)} {f.Mechanic}: {f.Summary}{(f.Confidence == Confidence.Certain ? "" : f.Confidence == Confidence.Likely ? " (likely)" : " (possible)")}";
}
