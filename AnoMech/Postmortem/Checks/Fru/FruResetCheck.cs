using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// People leaving the arena: together to restart, which is nobody's mistake, or one alone.
public sealed class FruResetCheck : IMechanicCheck
{
    private const double Moment = 5, RecentDamageDown = 30;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse || DeathCause.GaveUpAt(pull) is not { } gaveUp) yield break;
        var jumps = pull.Deaths.Where(d => d.T >= gaveUp - 0.05 && P1Log.Fell(d) && pull.Get(d.Victim) != null).ToList();
        if (jumps.Count == 0) yield break;
        // Somebody dying to a hit first is what they are restarting over.
        var first = pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && d.T < gaveUp).ToList().Count == 0
                    && !pull.Hits.Any(h => h.T > gaveUp - Moment && h.T < gaveUp && Pull.IsPlayer(h.Target) && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h));
        var marked = pull.Statuses.Where(s => FruLog.Weakens(s) && Pull.IsPlayer(s.Target) && s.Gained < gaveUp && s.Gained > gaveUp - RecentDamageDown).Select(s => s.Target).Distinct().ToList();
        yield return new(gaveUp, "Reset", "The party jumped off the arena to restart")
        {
            Detail = marked.Count > 0 ? $"Just before, {P1Log.Names(pull, marked)} had picked up {FruLog.Weakening(pull, marked, gaveUp - RecentDamageDown, gaveUp)}." : first ? "Nobody is named, because no mistake was recognised just before it." : "",
            Victims = jumps.Select(d => d.Victim).Distinct().ToList(), Confidence = first ? Confidence.Certain : Confidence.Possible, Impact = first ? Impact.Wipes : Impact.Hurts,
            Until = jumps[^1].T + 0.1, Key = Judge.ResetKey,
        };
    }
}
