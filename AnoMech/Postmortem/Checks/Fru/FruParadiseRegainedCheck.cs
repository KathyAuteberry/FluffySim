using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Paradise Regained with Wings Dark and Light: three towers, a cleave at each tank in turn, and after each
// cleave a tank buster at the player closest to Pandora (dark) or furthest from her (light).
public sealed class FruParadiseRegainedCheck : IMechanicCheck
{
    private const string Mechanic = "Wings Dark and Light";
    private const uint LightCleave = 40314, DarkCleave = 40315, LightBuster = 39879, DarkBuster = 39880, Tower = 40320, NearTether = 1, FarTether = 2, Provoke = 7533;
    private const double LostAttention = 90, Casting = 7.2;
    private const uint Weakness = 43, BrinkOfDeath = 44;
    private const float FirstOff = 25, SecondOff = 15, Near = 5, Far = 12;

    private static readonly Vector2[] Towers = [new(0, 7), new(-6.06f, -3.5f), new(6.06f, -3.5f)];

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var cleaves = FruLog.Resolves(pull, 0, double.MaxValue, LightCleave, DarkCleave).Where(r => r.Count > 0).OrderBy(r => r[0].T).ToList();
        for (var i = 0; i < cleaves.Count; i++)
        {
            var second = i > 0 && cleaves[i][0].T - cleaves[i - 1][0].T < 5;
            if (Cleave(pull, cleaves[i], second ? cleaves[i - 1][0].T : cleaves[i][0].T, second) is { } cleave) yield return cleave;
        }
        foreach (var buster in FruLog.Resolves(pull, 0, double.MaxValue, LightBuster, DarkBuster).Where(r => r.Count > 0))
            if (Buster(pull, buster) is { } found) yield return found;
    }

    // Each cleave leaves one third of the arena safe, counted from the tank it is aimed at. That tank has to
    // stand opposite the first tower, and for the second cleave 60 degrees to one side of it.
    private static Finding? Cleave(Pull pull, List<Hit> hits, double first, bool second)
    {
        var t = hits[0].T;
        var others = P1Log.Members(pull, hits.Select(h => h.Target)).Where(m => !m.IsTank).ToList();
        if (others.Count == 0 || !P1Log.StillOpen(pull, t)) return null;
        var whom = others.Count <= 3 ? P1Log.Names(others) : $"{others.Count} others";
        if (pull.HitsOf(Tower, first - 1, first + 1).Select(h => P1Log.At(pull, h.Target, h.T)).FirstOrDefault(at => at is not null) is not { } soaker)
            return FruLog.Report(pull, t, Mechanic, $"Pandora's cleave hit {whom}", "Only one tank is meant to be in it.", hits, [], Confidence.Certain);

        var tower = Towers.MinBy(x => Vector2.Distance(x, soaker));
        var turn = !second ? MathF.PI : hits[0].Action == LightCleave ? MathF.PI / 3 : -MathF.PI / 3;
        var spot = new Vector2(tower.X * MathF.Cos(turn) - tower.Y * MathF.Sin(turn), tower.X * MathF.Sin(turn) + tower.Y * MathF.Cos(turn));
        var tanks = pull.Party.Where(m => m.IsTank && !pull.IsDead(m.Id, t) && P1Log.At(pull, m.Id, t) is not null).ToList();
        var inPlace = tanks.Where(m => FruLog.Degrees(P1Log.At(pull, m.Id, t)!.Value, spot) < (second ? SecondOff : FirstOff)).ToList();
        var struck = tanks.Where(m => hits.Any(h => h.Target == m.Id)).ToList();
        var rule = second
            ? "For the second cleave the other tank has to have Pandora's attention and stand between the first tower and the next one, on the side away from the party."
            : "The first tank has to have Pandora's attention and stand opposite the first tower.";
        if (inPlace.Count == 1 && struck.FirstOrDefault(m => m != inPlace[0]) is { } facing)
        {
            var (blamed, why) = Unattended(pull, inPlace[0], first, second);
            why += Handicap(pull, inPlace[0], first);
            return FruLog.Report(pull, t, Mechanic, $"Pandora was facing {facing.Name} and not {inPlace[0].Name}, so her {(second ? "second" : "first")} cleave hit {whom}", $"{why} {rule}", hits, blamed, Confidence.Likely);
        }
        if (inPlace.Count == 0 && struck is [var tank])
            return FruLog.Report(pull, t, Mechanic, $"{tank.Name} was not in the right spot for Pandora's {(second ? "second" : "first")} cleave, so it hit {whom}", rule, hits, [tank], Confidence.Likely);
        return FruLog.Report(pull, t, Mechanic, $"{whom} stood in Pandora's {(second ? "second" : "first")} cleave", "Each one leaves only a third of the arena safe, to one side of the tank it is aimed at.", hits, others.Count <= 2 ? others : [], Confidence.Likely);
    }

    // The first cleave goes at whoever has Pandora when the cast starts, the second at whoever has her after that.
    private static (List<Member> Blamed, string Why) Unattended(Pull pull, Member tank, double first, bool second)
    {
        if (pull.Deaths.LastOrDefault(d => d.Victim == tank.Id && d.T < first && d.T > first - LostAttention) is { } death)
            return (FruLog.Blamed(pull, death), $"She had let go of {tank.Name} when they died. {FruLog.Because(pull, death)}");
        var provoked = pull.HitsOf(Provoke, first - 15, first + 5).Where(h => h.Source == tank.Id).Select(h => (double?)h.T).FirstOrDefault();
        if (!second && provoked > first - Casting) return ([tank], $"{tank.Name} only provoked her after the cast had begun, which is too late for the first cleave.");
        if (second && provoked is null) return ([tank], $"{tank.Name} didn't provoke her.");
        if (second && provoked > first) return ([tank], $"{tank.Name} only provoked her after the first cleave.");
        return ([], "Nobody is named, because the log doesn't show why she had turned.");
    }

    // What else makes it hard for a tank to keep a boss. A missing tank stance would too, but a pull only
    // knows statuses that were gained or lost during it.
    private static string Handicap(Pull pull, Member tank, double t)
    {
        bool Has(uint status) => pull.Statuses.Any(s => s.Target == tank.Id && s.Status == status && s.Gained < t && s.Gained + s.Duration > t && (s.Lost ?? t) >= t);
        var had = new[]
        {
            Has(P1Log.DamageDown) ? "Damage Down" : "", Has(FruLog.MarkOfMortality) ? "Mark of Mortality" : "", Has(Weakness) || Has(BrinkOfDeath) ? "Weakness" : "",
        }.Where(x => x != "").ToList();
        return had.Count == 0 ? "" : $" {tank.Name} had {string.Join(" and ", had)} too, which makes it harder to keep her.";
    }

    private static Finding? Buster(Pull pull, List<Hit> hits)
    {
        var t = hits[0].T;
        var dark = hits[0].Action == DarkBuster;
        var others = P1Log.Members(pull, hits.Select(h => h.Target)).Where(m => !m.IsTank).ToList();
        if (others.Count == 0 || !P1Log.StillOpen(pull, t)) return null;
        const string rule = "The dark tank buster goes for whoever is closest to Pandora, the light one for whoever is furthest away.";
        var kind = dark ? "dark" : "light";
        if (pull.Tethers.LastOrDefault(x => x.Id == (dark ? NearTether : FarTether) && x.T < t && x.T > t - 10) is not { } tether || pull.Get(tether.Target) is not { } bait) return null;
        if (bait.IsTank)
            return FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(others)} stood too close to {bait.Name}, who had the {kind} tank buster", rule, hits, others.Count <= 2 ? others : [], Confidence.Likely);
        // The tether shows where it is going a moment before positions in the log catch up.
        float Out(Member m)
        {
            var track = pull.TrackOf(m.Id, tether.T, tether.T + 1.5).Select(p => p.At.Length()).DefaultIfEmpty(P1Log.At(pull, m.Id, tether.T)?.Length() ?? (dark ? 99 : 0)).ToList();
            return dark ? track.Min() : track.Max();
        }
        var tanks = pull.Party.Where(m => m.IsTank && !pull.IsDead(m.Id, t)).ToList();
        // With a tank dying to the cleave just before, the buster had nobody else to go to.
        if (tanks.Any(m => pull.Hits.Any(h => h.Target == m.Id && !Pull.IsPlayer(h.Source) && h.T < t - 0.05 && h.T > t - 4 && P1Log.Killed(pull, h)))) return null;
        if ((dark ? tanks.MinBy(Out) : tanks.MaxBy(Out)) is not { } tank) return null;
        var tankWrong = dark ? Out(tank) > Near : Out(tank) < Far;
        return FruLog.Report(pull, t, Mechanic, tankWrong ? $"{tank.Name} was too {(dark ? "far from" : "close to")} Pandora to take the {kind} tank buster, so it went for {bait.Name}"
            : $"{bait.Name} was {(dark ? "closer to" : "further from")} Pandora than {tank.Name}, so the {kind} tank buster went for them",
            $"{tank.Name} was {P1Log.Yalms(Out(tank))} away and {bait.Name} {P1Log.Yalms(Out(bait))}. {rule}", hits, [tankWrong ? tank : bait], Confidence.Likely);
    }
}
