using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Pairs or circles on everyone, after the mirrors and again after Light Rampant.
public sealed class FruBanishCheck : IMechanicCheck
{
    private const string Mechanic = "Banish III";
    private const uint Pairs = 40222, Spread = 40223;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var spread in FruLog.Waves(pull, 1, 0, pull.Length, Spread))
            if (FruLog.Counts(pull, spread[0][0].T) && FruLog.Overlap(pull, spread, Mechanic, "Everyone takes their own circle and needs to stand apart.") is { } overlap) yield return overlap;
        foreach (var pairs in FruLog.Waves(pull, 1, 0, pull.Length, Pairs))
            if (FruLog.Counts(pull, pairs[0][0].T) && Paired(pull, pairs) is { } found) yield return found;
    }

    private static Finding? Paired(Pull pull, List<List<Hit>> pairs)
    {
        if (pairs.All(p => p.Count == 2)) return null;
        var hit = pairs.SelectMany(p => p).ToList();
        var missing = pull.Party.Where(m => hit.All(h => h.Target != m.Id)).ToList();
        var alone = P1Log.Members(pull, pairs.Where(p => p.Count == 1).Select(p => p[0].Target));
        if (missing.Count is 1 or 2 && alone.Count == missing.Count)
            return FruLog.Report(pull, hit[0].T, Mechanic, $"{P1Log.Names(alone)} took the hit alone, and {P1Log.Names(missing)} {P1Log.Were(missing)} with nobody",
                "The party takes this hit in pairs. Nobody is named, because the log doesn't show who was out of place.", hit, [], Confidence.Likely);
        return missing.Count is > 0 and <= 2
            ? FruLog.Report(pull, hit[0].T, Mechanic, $"{P1Log.Names(missing)} didn't share the hit with a partner{(alone.Count > 0 ? $", so {P1Log.Names(alone)} took it alone" : "")}", "The party takes this hit in pairs.", hit, missing, Confidence.Certain)
            : FruLog.Report(pull, hit[0].T, Mechanic, "The pairs were too close together and hit each other", "The party takes this hit in pairs, each pair apart from the next.", hit, [], Confidence.Likely);
    }
}
