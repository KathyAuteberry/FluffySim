using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Powder Mark Trail leaves its tank vulnerable to the next auto-attacks and marked: sixteen seconds
// later the mark explodes on them and on whoever is closest, which has to be the other tank.
// The mark goes off early when its tank dies.
public sealed class FruPowderMarkCheck : IMechanicCheck
{
    private const string Mechanic = "Powder Mark Trail";
    private const uint Buster = 40168, Explosion = 40169, AutoAttack = 40116, Provoke = 0x1D6D;
    private const float ExplosionRadius = 10f;
    private const double MarkTime = 15;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var buster in pull.HitsOf(Buster).Where(h => Pull.IsPlayer(h.Target)))
        {
            if (!P1Log.StillOpen(pull, buster.T) || pull.Get(buster.Target) is not { } tank) continue;
            var exploded = pull.HitsOf(Explosion, buster.T, buster.T + 20).Where(h => Pull.IsPlayer(h.Target)).ToList();
            var auto = pull.HitsOf(AutoAttack, buster.T, buster.T + 8).FirstOrDefault(h => h.Target == tank.Id && P1Log.Killed(pull, h));
            if (P1Log.Killed(pull, buster) || auto != null)
            {
                var early = exploded.Where(h => h.T < buster.T + 8).ToList();
                var after = early.Count > 0 && P1Log.KilledBy(pull, early.Where(h => h.Target != tank.Id)).Count > 0 ? " Their mark went off as they died and hit the players nearby." : "";
                yield return auto == null || P1Log.Killed(pull, buster) ? TooHard(pull, tank, buster, early, after) : NoSwap(pull, tank, buster, auto, early, after);
                continue;
            }
            var last = exploded.Where(h => h.T > buster.T + MarkTime).ToList();
            if (last.Count > 0 && FruLog.Counts(pull, last[0].T) && InParty(pull, tank, last) is { } found) yield return found;
        }
    }

    private static Finding TooHard(Pull pull, Member tank, Hit buster, List<Hit> early, string after)
        => new(buster.T, Mechanic, $"{tank.Name} died to the tankbuster: {P1Log.Thousands(buster.Damage)} damage on {P1Log.Thousands(buster.HpBefore)} health")
        {
            Detail = $"{(Mitigation.Missed(pull, buster) is { } gone ? $"{gone.Name} ran out {P1Log.Seconds(gone.Early)} before the hit; with it, {tank.Name} would have lived." : "It needed more mitigation or healing.")} Nobody is named, because the log doesn't show whose was missing.{after}",
            Evidence = [new(buster.T, Mitigation.Describe(pull, buster))], Victims = [tank.Id, .. P1Log.KilledBy(pull, early)], Confidence = Confidence.Certain, Until = buster.T + 7,
        };

    private static Finding NoSwap(Pull pull, Member tank, Hit buster, Hit auto, List<Hit> early, string after)
    {
        var other = pull.Party.FirstOrDefault(m => m.IsTank && m != tank && !pull.IsDead(m.Id, buster.T));
        var provoked = other != null && pull.HitsOf(Provoke, buster.T - 6, auto.T).Any(h => h.Source == other.Id);
        return new(auto.T, Mechanic, other == null ? $"{tank.Name} kept the boss after the tankbuster and died to the next auto-attack"
            : provoked ? $"{other.Name}'s Provoke didn't take the boss in time, and the next auto-attack killed {tank.Name}"
            : $"{other.Name} didn't provoke, and the next auto-attack killed {tank.Name}")
        {
            Detail = $"The tankbuster makes its target take far more damage, so the other tank has to take the boss before the next auto-attack.{after}",
            AtFault = other == null || provoked ? [] : [other], Victims = [tank.Id, .. P1Log.KilledBy(pull, early)],
            Confidence = Confidence.Likely, Until = auto.T + 5,
        };
    }

    private static Finding? InParty(Pull pull, Member tank, List<Hit> hits)
    {
        var others = P1Log.Members(pull, hits.Where(h => pull.Get(h.Target) is { IsTank: false }).Select(h => h.Target));
        if (others.Count == 0) return null;
        var t = hits[0].T;
        var second = pull.Party.FirstOrDefault(m => m.IsTank && m != tank);
        var near = P1Log.At(pull, tank.Id, t);
        var secondAway = near is { } a && second != null && P1Log.At(pull, second.Id, t) is { } b
                         && others.Any(m => P1Log.At(pull, m.Id, t) is { } c && Vector2.Distance(a, c) < Vector2.Distance(a, b));
        var secondLeft = secondAway && Vector2.Distance(near!.Value, P1Log.At(pull, second!.Id, t)!.Value) > ExplosionRadius;
        var inFirst = near is { } n && others.All(m => P1Log.At(pull, m.Id, t) is { } c && Vector2.Distance(n, c) < ExplosionRadius);
        var who = P1Log.Names(others);
        return FruLog.Report(pull, t, "Burn Mark", secondAway
                ? $"{who} {P1Log.Were(others)} closer to {tank.Name} than {second!.Name} was, so the second explosion went off on them"
                : $"{who} stood too close to {(inFirst ? tank.Name : "the tanks")} when the mark exploded",
            "The mark explodes on the marked tank and on the player closest to them. The two tanks take it together, more than 10y from everyone else.",
            hits, others.Count > 2 ? [tank] : secondLeft ? [.. others, second!] : others, others.Count > 2 || secondAway ? Confidence.Likely : Confidence.Certain);
    }
}
