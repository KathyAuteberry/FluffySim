using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Spirit Taker comes in Apocalypse, Darklit Dragonsong and Crystallize Time.
public sealed class FruSpiritTakerCheck : IMechanicCheck
{
    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
        => FruLog.Waves(ctx.Pull, 1, 0, double.MaxValue, FruLog.SpiritTaker).Select(w => w.SelectMany(r => r).ToList()).Where(jump => jump.Count > 1).Select(jump => Thrown(ctx.Pull, jump)).OfType<Finding>();

    // It jumps at one player, and whoever else is that close goes flying over the edge.
    private static Finding? Thrown(Pull pull, List<Hit> jump)
    {
        var t = jump[0].T;
        if (Judge.Collapse(pull) is not { } collapse || !P1Log.StillOpen(pull, t)) return null;
        var gone = pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && P1Log.Fell(d) && d.T > t && d.T < t + 5 && jump.Any(h => h.Target == d.Victim)).Select(d => d.Victim).Distinct().ToList();
        if (gone.Count == 0) return null;
        var close = P1Log.Members(pull, jump.Select(h => h.Target));
        return FruLog.Report(pull, t, "Spirit Taker", $"{P1Log.Names(close)} stood too close together, so {P1Log.Names(pull, gone)} {(gone.Count == 1 ? "was" : "were")} thrown off the arena",
            $"Spirit Taker jumps at one player and throws anyone within 5y of them off. Everyone needs their own spot.{(close.Count == 2 ? " The log doesn't show which of the two was out of place." : "")}", [], close, Confidence.Likely, alsoKilled: gone) is { } found
            ? found with { Until = t + 6 } : null;
    }
}
