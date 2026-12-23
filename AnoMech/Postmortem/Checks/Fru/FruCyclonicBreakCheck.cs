using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A cone at every player, then either a circle on each or one on every second player for a pair.
// It comes twice: at the start, and again after Utopian Sky.
public sealed class FruCyclonicBreakCheck : IMechanicCheck
{
    private const string Mechanic = "Cyclonic Break";
    private const uint Cone = 40145, FollowingCone = 40146, Pairs = 40147, Spread = 40149;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var cones in FruLog.Waves(pull, 1, 0, 80, Cone))
        {
            var t = cones[0][0].T;
            if (!FruLog.Counts(pull, t)) continue;
            if (FruLog.Overlap(pull, cones, Mechanic, "The first cones go at every player, so each of the eight needs their own direction from the boss.") is { } overlap)
            {
                yield return overlap;
                continue;
            }
            if (FruLog.Struck(pull, pull.HitsOf(FollowingCone, t, t + 8), Mechanic, "a cone", "The cones turn a step at a time; move into a gap that has just been hit.") is { } struck) yield return struck;
            if (!FruLog.Counts(pull, t + 2)) continue;
            if (FruLog.Overlap(pull, FruLog.Resolves(pull, t, t + 4, Spread), Mechanic, "With lightning everyone takes their own circle and needs to stand apart.") is { } spread) yield return spread;
            if (Paired(pull, FruLog.Resolves(pull, t, t + 4, Pairs)) is { } pairs) yield return pairs;
        }
    }

    private static Finding? Paired(Pull pull, List<List<Hit>> pairs)
    {
        if (pairs.Count != 4 || pairs.All(p => p.Count == 2)) return null;
        var hit = pairs.SelectMany(p => p).ToList();
        var alone = P1Log.Members(pull, pairs.Where(p => p.Count == 1).Select(p => p[0].Target));
        var elsewhere = pull.Party.Where(m => hit.All(h => h.Target != m.Id)).ToList();
        var crowd = pairs.Where(p => p.Count > 2).SelectMany(p => p).ToList();
        return elsewhere.Count is > 0 and <= 2
            ? FruLog.Report(pull, hit[0].T, Mechanic, $"{P1Log.Names(elsewhere)} didn't share the hit with a partner{(alone.Count > 0 ? $", so {P1Log.Names(alone)} took it alone" : "")}",
                "With fire the party takes the hit in pairs.", hit, elsewhere, Confidence.Certain)
            : FruLog.Report(pull, hit[0].T, Mechanic, $"The pairs were too close together: {P1Log.Names(pull, crowd.Select(h => h.Target))} were hit by each other's",
                "With fire the party takes the hit in pairs, each pair apart from the next.", hit, [], Confidence.Likely);
    }
}
