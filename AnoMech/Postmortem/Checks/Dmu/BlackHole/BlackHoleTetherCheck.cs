using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Postmortem.Checks.Dmu.BlackHole;

// Deaths to a Nothingness that belonged to someone else.
public sealed class BlackHoleTetherCheck : IMechanicCheck
{
    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var tethers = new BlackHoleTethers(pull);
        var blamed = new Dictionary<(string, string), (BlackHoleTethers.Blame Blame, List<(Death Death, Hit Hit)> Deaths)>();
        foreach (var shot in tethers.Shots)
        foreach (var hit in shot.Beams.SelectMany(b => b.Hits))
        {
            if (Killed(pull, hit) is not { } death) continue;
            // The blow that killed may have been their own; an earlier one that wasn't is then what used them up.
            var why = tethers.Shots.Where(s => s.Index <= shot.Index && s.Beams.Any(b => b.Hits.Any(h => h.Target == hit.Target)))
                .Where(s => !tethers.Planned(s.Index, hit.Target)).Select(s => tethers.WhyHit(s, hit.Target)).LastOrDefault(b => b != null);
            if (why == null) continue;
            var key = (why.Summary, string.Join('|', why.AtFault.Select(m => m.Id)));
            if (!blamed.TryGetValue(key, out var entry)) blamed[key] = entry = (why, []);
            entry.Deaths.Add((death, hit));
        }
        foreach (var (why, deaths) in blamed.Values)
        {
            if (BlackHoleHits.Dead(pull, why.T) >= 2) continue;
            var victims = deaths.Select(d => d.Death.Victim).Distinct().ToList();
            yield return new(why.T, "Black Hole tethers", why.Summary)
            {
                Detail = why.Detail,
                AtFault = why.AtFault,
                Victims = victims,
                Confidence = why.Confidence,
                Until = deaths.Max(d => d.Death.T),
                Evidence = why.Evidence.Append(new(deaths[0].Hit.T, $"{string.Join(" and ", victims.Select(pull.NameOf))} had no Primordial Crust left and died to the extra Nothingness."))
                    .Concat(HealersGone(pull, deaths[0].Death.T)).OrderBy(e => e.T).ToList(),
                Key = $"tether:{why.T:F1}",
            };
        }
    }

    private static Death? Killed(Pull pull, Hit hit)
        => hit.Damage < hit.HpBefore || HadCrust(pull, hit) ? null : pull.Deaths.FirstOrDefault(d => d.Victim == hit.Target && d.T >= hit.T && d.T < hit.T + 5);

    internal static bool HadCrust(Pull pull, Hit hit) => pull.Has(hit.Target, StatusId.PrimordialCrust, hit.T);

    private static IEnumerable<Evidence> HealersGone(Pull pull, double from)
    {
        var healers = pull.Party.Where(m => m.IsHealer).ToList();
        var last = healers.Select(h => pull.Deaths.FirstOrDefault(d => d.Victim == h.Id && d.T >= from - 0.1 && d.T < from + 15)).ToList();
        if (healers.Count == 2 && last.All(d => d != null)) yield return new(last.Max(d => d!.T), "Both healers were dead.");
    }
}
