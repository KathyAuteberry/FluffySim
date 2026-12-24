using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Hits that come at every player still come eight times when somebody is dead, so one of the living
// takes two and usually dies.
public sealed class FruDoubledCheck : IMechanicCheck
{
    private const double RaiseTime = 40;
    private static readonly Dictionary<uint, string> Each = new() { [40223] = "Banish III", [40188] = "House of Light", [40274] = "Dark Eruption" };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var (action, name) in Each)
            foreach (var wave in FruLog.Waves(pull, 1, 0, pull.Length, action))
            {
                var hits = wave.SelectMany(w => w).ToList();
                // Only some players have Dark Eruption in Ultimate Relativity.
                if (hits.Count < 7) continue;
                var t = hits[0].T;
                var missing = pull.Party.Where(m => hits.All(h => h.Target != m.Id)).ToList();
                if (missing.Count is 0 or > 2 || !P1Log.StillOpen(pull, t) || !missing.All(m => pull.Deaths.Any(d => d.Victim == m.Id && d.T < t && d.T > t - RaiseTime))) continue;
                var twice = P1Log.Members(pull, hits.GroupBy(h => h.Target).Where(g => g.Count() > 1).Select(g => g.Key).Where(id => hits.Any(h => h.Target == id && P1Log.Killed(pull, h))));
                if (twice.Count == 0) continue;
                var deaths = missing.Select(m => pull.Deaths.Last(d => d.Victim == m.Id && d.T < t)).ToList();
                var blamed = deaths.SelectMany(d => FruLog.Blamed(pull, d)).Distinct().ToList();
                yield return new(t, name, $"{P1Log.Names(missing)} {P1Log.Were(missing)} missing after an earlier death, so {P1Log.Names(twice)} took {(missing.Count == 1 ? "their" : "a second")} hit as well")
                {
                    Detail = $"It comes at eight players no matter how many are up.{string.Concat(deaths.Select(d => $" {FruLog.Because(pull, d)}"))}",
                    AtFault = blamed,
                    Victims = twice.Select(m => m.Id).ToList(), Confidence = Confidence.Likely, Until = t + 4,
                };
            }
    }
}
