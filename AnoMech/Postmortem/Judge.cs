using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem;

// Picks the mistake that decided the pull: the earliest one whose consequences reach the collapse,
// not the one nearest the first death.
public static class Judge
{
    // A deliberate restart follows whatever went wrong before it and is never a second mistake.
    public const string ResetKey = "reset";

    public static Verdict Decide(Pull pull, IReadOnlyList<Finding> all)
    {
        var collapse = Collapse(pull);
        var findings = all.Where(f => CostSomething(f, all, collapse, pull, [])).OrderBy(f => f.T).ToList();
        if (pull.Outcome == Outcome.Clear || (collapse == null && pull.Outcome != Outcome.Wipe)) return new(pull, null, [], findings, null, null);

        var decisive = findings.Where(f => f.Confidence >= Confidence.Likely && f.Impact >= Impact.Kills && Reaches(f, findings, collapse, pull, [])).ToList();
        var cause = decisive.FirstOrDefault();
        var suspect = findings.FirstOrDefault(f => f.Confidence == Confidence.Possible && f.Impact >= Impact.Kills && (cause == null || f.T < cause.T)
                                                   && Reaches(f, findings, collapse, pull, []));
        var chain = cause == null ? [] : Chain(cause, decisive);
        return new(pull, cause, chain, findings.Except(chain).Where(f => f != suspect).ToList(), suspect, collapse)
        {
            // Once people are down, what the rest get wrong is mostly a consequence.
            AlsoDecisive = decisive.Except(chain).Where(f => collapse == null || f.T <= collapse.T).ToList(),
        };
    }

    // Being off and getting away with it is not a mistake worth reporting.
    private static bool CostSomething(Finding f, IReadOnlyList<Finding> all, Death? collapse, Pull pull, HashSet<Finding> seen)
    {
        if (f.Impact == Impact.Harmless || !seen.Add(f)) return false;
        if (f.MechanicFailed || KilledSomeone(f, pull)) return true;
        if (f.Impact == Impact.Wipes && pull.Outcome == Outcome.Wipe && collapse != null && Reaches(f, [f], collapse, pull, [])) return true;
        return all.Any(next => Causes(f, next) && CostSomething(next, all, collapse, pull, seen));
    }

    private static bool KilledSomeone(Finding f, Pull pull)
        => pull.Deaths.Any(d => d.T >= f.T - 0.5 && d.T <= f.Until && f.Victims.Contains(d.Victim));

    private static bool Causes(Finding f, Finding next) => next.Key != "" && f.LeadsTo.Contains(next.Key) && next.T >= f.T - 0.5;

    // Someone who has only just been raised is hardly back on their feet, and going down again is the same trouble.
    private const double Steady = 8;

    // The first death after the last moment all eight were up. Earlier deaths were recovered from.
    public static Death? Collapse(Pull pull)
    {
        Death? start = null;
        foreach (var death in pull.Deaths.OrderBy(d => d.T))
        {
            if (!pull.Party.Any(m => m.Id == death.Victim)) continue;
            if (start == null || (pull.Party.All(m => !pull.IsDead(m.Id, death.T - 0.05)) && !pull.IsDead(death.Victim, death.T - Steady))) start = death;
        }
        return start;
    }

    private static bool Reaches(Finding f, IReadOnlyList<Finding> all, Death? collapse, Pull pull, HashSet<Finding> seen)
    {
        if (!seen.Add(f)) return false;
        if (f.Impact == Impact.Wipes && (pull.WipeAt is not { } wipe || (f.T <= wipe && Recovered(pull, f) == false))) return true;
        // A mistake that killed someone in the collapse counts even when others died a moment earlier.
        if (collapse != null && pull.Deaths.Any(d => d.T >= collapse.T - 0.05 && d.T >= f.T - 0.5 && d.T <= f.Until && f.Victims.Contains(d.Victim))) return true;
        return all.Any(next => Causes(f, next) && Reaches(next, all, collapse, pull, seen));
    }

    // All eight up well after a supposed wipe mistake means the party survived it.
    private static bool Recovered(Pull pull, Finding f)
        => pull.WipeAt is { } wipe && f.Until + 20 < wipe && pull.Party.All(m => !pull.IsDead(m.Id, f.Until + 20)) && !pull.Deaths.Any(d => d.T > f.T && d.T <= f.Until + 20);

    private static List<Finding> Chain(Finding cause, List<Finding> decisive)
    {
        var chain = new List<Finding> { cause };
        for (var i = 0; i < chain.Count; i++)
            chain.AddRange(decisive.Where(f => f.Key != "" && (chain[i].LeadsTo.Contains(f.Key) || (f.Key == ResetKey && f.T >= cause.T)) && !chain.Contains(f)).ToList());
        return chain.OrderBy(f => f.T).ToList();
    }
}
