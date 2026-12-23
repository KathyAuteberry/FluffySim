using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Apocalypse: three Dark Water stacks with Spirit Taker, the lights, Dark Eruption and Darkest Dance between them.
public sealed class FruApocalypseCheck : IMechanicCheck
{
    private const string Mechanic = "Apocalypse";
    private const uint Start = 40270, Water = 40271, Light = 40297, Eruption = 40274, Dance = 40182, DancePush = 40183;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.Casts.FirstOrDefault(c => c.Action == Start) is not { } cast) yield break;
        var (from, to) = (cast.T, cast.T + 60);

        if (pull.HitsOf(FruLog.SpiritTaker, from, from + 25).Where(h => Pull.IsPlayer(h.Target)).ToList() is { Count: > 1 } jump && Thrown(pull, jump) is { } thrown) yield return thrown;
        foreach (var wave in FruLog.Waves(pull, 1, from, to, Water))
            if (FruLog.Counts(pull, wave[0][0].T) && FruLog.Uneven(pull, wave, 4, "Dark Water III", "Each of the two stacks needs exactly four players.", Drowned(pull, wave)) is { Victims.Count: > 0 } uneven) yield return uneven;
        if (FruLog.Struck(pull, pull.HitsOf(Light, from, to), Mechanic, "one of the lights", "The lights spread around the arena in steps. The first safe spots are where they started moving away from.") is { } struck) yield return struck;
        var spread = FruLog.Resolves(pull, from, to, Eruption);
        if (spread.Count > 0 && spread.SelectMany(r => r).FirstOrDefault() is { } any && FruLog.Counts(pull, any.T)
            && FruLog.Overlap(pull, spread, Mechanic, "Dark Eruption is a circle on every player and needs 6y between them.") is { } overlap) yield return overlap;
        if (Danced(pull, pull.HitsOf(Dance, from, to).Where(h => Pull.IsPlayer(h.Target)).ToList()) is { } danced) yield return danced;
        if (pull.HitsOf(DancePush, from, to).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is { } push && P1Log.StillOpen(pull, push.T)
            && FruLog.KnockedOff(pull, push, Mechanic, "After Darkest Dance the boss knocks everyone 21y away from the tank. Stand close to it.") is { } off) yield return off;
    }

    // A stack that is a player short can also kill everyone in it exactly two seconds later, however little it took.
    private static List<uint> Drowned(Pull pull, List<List<Hit>> stacks)
        => Judge.Collapse(pull) is not { } collapse ? [] : pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && P1Log.Fell(d)
            && stacks.Any(s => s.Count < 4 && d.T > s[0].T + 1.8 && d.T < s[0].T + 2.2 && s.Any(h => h.Target == d.Victim))).Select(d => d.Victim).Distinct().ToList();

    // It jumps at one player, and whoever else is that close goes flying over the edge.
    private static Finding? Thrown(Pull pull, List<Hit> jump)
    {
        var t = jump[0].T;
        if (Judge.Collapse(pull) is not { } collapse || !P1Log.StillOpen(pull, t)) return null;
        var gone = pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && P1Log.Fell(d) && d.T > t && d.T < t + 5 && jump.Any(h => h.Target == d.Victim)).Select(d => d.Victim).Distinct().ToList();
        if (gone.Count == 0) return null;
        var close = P1Log.Members(pull, jump.Select(h => h.Target));
        return FruLog.Report(pull, t, "Spirit Taker", $"{P1Log.Names(close)} stood too close together, so {P1Log.Names(pull, gone)} {(gone.Count == 1 ? "was" : "were")} thrown off the arena",
            "Spirit Taker jumps at one player and throws anyone within 5y of them off. Everyone needs their own spot.", [], close, Confidence.Certain, alsoKilled: gone) is { } found
            ? found with { Until = t + 6 } : null;
    }

    private static Finding? Danced(Pull pull, List<Hit> hits)
    {
        if (hits.Count == 0 || !P1Log.StillOpen(pull, hits[0].T) || FruLog.KilledBy(pull, hits).Count == 0) return null;
        const string rule = "Darkest Dance jumps at the player furthest away: a tank alone, well outside and with their invulnerability on.";
        var t = hits[0].T;
        var tanks = P1Log.Members(pull, hits.Select(h => h.Target)).Where(m => m.IsTank).ToList();
        var others = P1Log.Members(pull, hits.Select(h => h.Target)).Where(m => !m.IsTank).ToList();
        if (hits.Count == 1)
            return tanks.Count == 1
                ? FruLog.Report(pull, t, "Darkest Dance", $"{tanks[0].Name} took it without an invulnerability", $"It did {P1Log.Thousands(hits[0].Damage)} damage. {rule}", hits, tanks, Confidence.Likely)
                : FruLog.Report(pull, t, "Darkest Dance", $"It jumped at {others[0].Name}, because no tank was further out", rule, hits, [], Confidence.Certain);
        // The tank it was for is the one who had moved out.
        var ranked = tanks.Select(m => (Member: m, Off: P1Log.At(pull, m.Id, t)?.Length() ?? 0)).OrderByDescending(x => x.Off).ToList();
        if (ranked.Count == 0) return FruLog.Report(pull, t, "Darkest Dance", $"No tank had moved out for it, so it hit {hits.Count} players", rule, hits, [], Confidence.Certain);
        if (ranked[0].Off < 6)
            return FruLog.Report(pull, t, "Darkest Dance", $"No tank had moved out for it, so it hit {hits.Count} players", rule, hits, ranked.Count == 1 ? [ranked[0].Member] : [], Confidence.Certain);
        var near = P1Log.Names(pull, hits.Where(h => h.Target != ranked[0].Member.Id).Select(h => h.Target));
        return FruLog.Report(pull, t, "Darkest Dance", $"{ranked[0].Member.Name} was only {P1Log.Yalms(ranked[0].Off)} out for it, so it also hit {near}", rule, hits, [ranked[0].Member], Confidence.Certain);
    }
}
