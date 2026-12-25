using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Somebody dying to a hit that was taken exactly as intended: a healing or mitigation gap, and the
// log can't say whose.
public sealed class P1RaidDamageCheck : IMechanicCheck
{
    // How many players each one hits when it is done right.
    private static readonly Dictionary<uint, (string Name, int Targets)> Expected = new()
    {
        [ActionId.FlagrantFireSpread] = ("Flagrant Fire III", 1),
        [ActionId.FlagrantFireStack] = ("the Flagrant Fire III stack", 4),
        [ActionId.WaveCannon] = ("Wave Cannon", 1),
        [ActionId.Explosion] = ("the Wave Cannon tower", 1),
        [ActionId.DoubleTroubleTrapBurst] = ("Double-trouble Trap", 3),
        [ActionId.LightOfJudgment] = ("Light of Judgment", 8),
        [ActionId.Gravitas] = ("Gravitas", 8),
        [ActionId.Vitrophyre] = ("Vitrophyre", 1),
        [ActionId.GravityIII] = ("Gravity III", 4),
    };

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse || collapse.T > P1Log.End) yield break;
        var deadly = pull.Hits.Where(h => h.T < P1Log.End && Expected.ContainsKey(h.Action) && Pull.IsPlayer(h.Target) && P1Log.Killed(pull, h) && P1Log.StillOpen(pull, h.T))
            .GroupBy(h => (h.Action, h.Target)).Where(g => g.Sum(h => h.Damage) >= g.First().HpBefore).SelectMany(g => g).ToList();
        foreach (var group in deadly.GroupBy(h => h.Action))
        {
            var first = group.First();
            var (name, targets) = Expected[group.Key];
            if (!P1Log.FullParty(pull, first.T)) continue;
            if (pull.HitsOf(group.Key, first.T - 1, first.T + 1).Where(h => Pull.IsPlayer(h.Target)).GroupBy(h => (h.Seq, h.Source)).Any(r => r.Count() != targets)) continue;
            // Far more than a full health bar means a vulnerability: somebody's mistake, and not this check's business.
            if (group.Any(h => h.Damage > h.MaxHp * 2)) continue;
            // Blizzard or Thunder a moment earlier is what brought them that low.
            if (group.Any(h => pull.Hits.Any(x => x.Target == h.Target && x.T > h.T - 2 && x.T <= h.T && x.Action is ActionId.BlizzardShown or ActionId.BlizzardHidden))) continue;
            // A thin fire stack is what left them low for the beams.
            if (group.Key == ActionId.WaveCannon && P1Log.Resolves(pull, ActionId.FlagrantFireStack, 30, 45).Any(r => r.Count is not (0 or 4))) continue;
            var hits = group.DistinctBy(h => h.Target).ToList();
            yield return new(first.T, name.StartsWith("the ") ? name[4..] : name, $"{P1Log.Names(pull, hits.Select(h => h.Target))} died to {name}, which was handled correctly")
            {
                Detail = Mitigation.Gap(pull, hits, Taken),
                Victims = hits.Select(h => h.Target).ToList(), Confidence = Confidence.Likely, Until = first.T + 4,
                Evidence = hits.Select(h => new Evidence(h.T, $"{pull.NameOf(h.Target)} had {P1Log.Thousands(h.HpBefore)} of {P1Log.Thousands(h.MaxHp)} health and took {P1Log.Thousands(Taken(h))}.{Mitigation.Before(pull, h.Target, h.T)} {Mitigation.Describe(pull, h)}")).ToList(),
                LeadsTo = [P1TrapCheck.FirstKey],
            };

            int Taken(Hit hit) => group.Where(x => x.Target == hit.Target).Sum(x => x.Damage);
        }
    }
}
