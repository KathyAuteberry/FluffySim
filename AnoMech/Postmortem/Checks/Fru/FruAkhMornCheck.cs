using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Akh Morn: each boss hits whoever it is attacking and everyone near them. The party shares them four and four,
// or one tank takes one alone and the other seven the second. Morn Afah: all eight together, with both bosses at about the same health.
public sealed class FruAkhMornCheck : IMechanicCheck
{
    private const uint Akh = 40303, AkhToo = 40248, Morn = FruLog.MornAfah;
    // Morn Afah left the party alive at a difference of 4.8% and killed it at 4.9%.
    private const double Apart = 0.0485;
    private const int BossHealth = 5_000_000;
    private const double LostAttention = 90;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var wave in FruLog.Waves(pull, 6, 0, double.MaxValue, Akh, AkhToo))
        {
            var t = wave[0][0].T;
            if (!P1Log.StillOpen(pull, t)) continue;
            var first = wave.Where(r => r[0].T < t + 0.5).ToList();
            if (first.Count != 2) continue;
            var both = first[0].Select(h => h.Target).Intersect(first[1].Select(h => h.Target)).ToHashSet();
            if (pull.Party.Where(m => m.IsTank && both.Contains(m.Id)).ToList() is not [var tank] || pull.Party.FirstOrDefault(m => m.IsTank && m != tank) is not { } other) continue;
            var death = pull.Deaths.LastOrDefault(d => d.Victim == other.Id && d.T < t && d.T > t - LostAttention);
            // Without a death to explain it, the other tank simply didn't have a boss.
            List<Member> blamed = death != null ? FruLog.Blamed(pull, death) : pull.IsDead(other.Id, t) ? [] : [other];
            if (FruLog.Report(pull, t, "Akh Morn", $"Both bosses were attacking {tank.Name}, so {(both.Count > 1 ? "their group" : "they")} took both Akh Morns",
                    $"{other.Name} has to hold one of the bosses.{(death == null ? "" : $" The bosses had let go of them when they died. {FruLog.Because(pull, death)}")}", wave.SelectMany(r => r), blamed, blamed.Count == 0 ? Confidence.Certain : Confidence.Likely) is { } found)
                yield return found with { Until = t + 8 };
        }

        foreach (var hits in FruLog.Resolves(pull, 0, double.MaxValue, Morn).Where(r => r.Count > 0))
        {
            var t = hits[0].T;
            if (!P1Log.StillOpen(pull, t) || FruLog.KilledBy(pull, hits).Count == 0) continue;
            // One player taking it alone keeps it off the others, who play on.
            if (hits.Count == 1 && Difference(pull, t) > Apart) continue;
            if (Difference(pull, t) is { } apart && apart > Apart && hits.Any(h => h.Damage > BossHealth))
            {
                yield return FruLog.Report(pull, t, "Morn Afah", FormattableString.Invariant($"The two bosses' health was {apart * 100:F1}% apart, so Morn Afah killed everyone it hit"), "Both have to be less than 4.8% apart when it goes off. Nobody is named, because the whole party's damage is behind that.", hits, [], Confidence.Certain)!;
                continue;
            }
            var missing = pull.Party.Where(m => hits.All(h => h.Target != m.Id)).ToList();
            if (missing.Count is 1 or 2 && FruLog.Counts(pull, t) && FruLog.Report(pull, t, "Morn Afah", $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in the Morn Afah stack", "All eight have to share it.", hits, missing, Confidence.Likely) is { } found) yield return found;
        }
    }

    private static double? Difference(Pull pull, double t)
    {
        var health = pull.Hits.Where(h => !Pull.IsPlayer(h.Target) && h.MaxHp > BossHealth && h.T > t - 15 && h.T <= t).GroupBy(h => h.Target).Select(g => (g.Last().HpBefore - g.Last().Damage) / (double)g.Last().MaxHp).ToList();
        return health.Count == 2 ? Math.Abs(health[0] - health[1]) : null;
    }
}
