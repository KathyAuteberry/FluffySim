using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A cone at every player, then either a circle on each or one on every second player for a pair.
// It comes twice: at the start, and again after Utopian Sky.
public sealed class FruCyclonicBreakCheck : IMechanicCheck
{
    private const string Mechanic = "Cyclonic Break";
    private const uint Cone = 40145, FollowingCone = 40146, Pairs = 40147, Spread = 40149;
    private const float OffSpot = 25;
    // Everyone turns an eighth of the way to the next direction for the circles, half of the party close in and half far out.
    private const float Turned = 22.5f, CloseIn = 6, FarOut = 14;
    private const float Astray = 3.5f, Clearly = 2.5f;

    public uint Territory => FruLog.Territory;

    public string? Strategy(Pull pull) => FruLog.Spots(pull) is not { } spots ? null
        : FruLog.OpensAsMana(spots) ? PullContext.ManaGroup : FruLog.OpensAsElemental(spots) ? PullContext.ElementalGroup : null;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var opening = FruLog.Spots(pull);
        foreach (var cones in FruLog.Waves(pull, 1, 0, 80, Cone))
        {
            var t = cones[0][0].T;
            if (!FruLog.Counts(pull, t)) continue;
            if (FruLog.Overlap(pull, cones, Mechanic, "The first cones go at every player, so each of the eight needs their own direction from the boss.") is { } overlap)
            {
                yield return OutOfDirection(pull, opening, overlap) is { } lost
                    ? overlap with { Summary = $"{lost.Name} was in {Other(overlap, lost)}'s direction, so their cones hit each other", AtFault = [lost], Confidence = Confidence.Likely } : overlap;
                continue;
            }
            if (FruLog.Struck(pull, pull.HitsOf(FollowingCone, t, t + 8), Mechanic, "a cone", "The cones turn a step at a time; move into a gap that has just been hit.") is { } struck) yield return struck;
            if (!FruLog.Counts(pull, t + 2)) continue;
            if (FruLog.Overlap(pull, FruLog.Resolves(pull, t, t + 4, Spread), Mechanic, "With lightning everyone takes their own circle and needs to stand apart.") is { } spread)
                yield return Strayed(pull, t, spread) is { } strayed
                    ? spread with { Summary = $"{strayed.Name} stood too close to {Other(spread, strayed)}, so their circles hit each other", AtFault = [strayed], Confidence = Confidence.Likely } : spread;
            if (Paired(pull, FruLog.Resolves(pull, t, t + 4, Pairs)) is { } pairs) yield return pairs;
        }
    }

    private static string Other(Finding pair, Member one) => pair.AtFault.First(m => m != one).Name;

    // Everyone keeps the direction they opened the fight with.
    private static Member? OutOfDirection(Pull pull, Dictionary<int, Member>? opening, Finding pair)
    {
        if (opening == null || pair.AtFault is not [var one, var two]) return null;
        bool Kept(Member m) => P1Log.At(pull, m.Id, pair.T) is { } at && opening.First(s => s.Value == m).Key == FruLog.Octant(at);
        return (Kept(one), Kept(two)) switch { (true, false) => two, (false, true) => one, _ => null };
    }

    // Of two whose circles met, the one well away from their place while the other was on theirs.
    private static Member? Strayed(Pull pull, double cones, Finding pair)
    {
        if (pair.AtFault is not [var one, var two]) return null;
        var from = pull.Party.Where(m => P1Log.At(pull, m.Id, cones) is not null && P1Log.At(pull, m.Id, pair.T) is not null).ToDictionary(m => m, m => FruLog.Octant(P1Log.At(pull, m.Id, cones)!.Value));
        if (from.Count < 7 || from.Values.Distinct().Count() < from.Count || !from.ContainsKey(one) || !from.ContainsKey(two)) return null;
        float Turn(Member m) => MathF.IEEERemainder(Direction(P1Log.At(pull, m.Id, pair.T)!.Value) - from[m] * 45, 360);
        var clockwise = from.Keys.Count(m => Turn(m) > 0);
        if (Math.Min(clockwise, from.Count - clockwise) > 1) return null;
        var way = clockwise > 1 ? Turned : -Turned;
        float Off(Member m)
        {
            var (sin, cos) = MathF.SinCos((from[m] * 45 + way) * MathF.PI / 180);
            var (at, spot) = (P1Log.At(pull, m.Id, pair.T)!.Value, new Vector2(sin, -cos));
            var far = Vector2.Distance(at, spot * FarOut);
            return m.IsTank || m.IsHealer || m.IsMelee ? MathF.Min(far, Vector2.Distance(at, spot * CloseIn)) : far;
        }
        var (worse, better) = Off(one) > Off(two) ? (one, two) : (two, one);
        return Off(worse) >= Astray && Off(better) <= Astray && Off(worse) - Off(better) >= Clearly ? worse : null;
    }

    private static float Direction(Vector2 at) => MathF.Atan2(at.X, -at.Y) * 180 / MathF.PI;

    private static Finding? Paired(Pull pull, List<List<Hit>> pairs)
    {
        if (pairs.Count != 4 || pairs.All(p => p.Count == 2)) return null;
        var hit = pairs.SelectMany(p => p).ToList();
        var alone = P1Log.Members(pull, pairs.Where(p => p.Count == 1).Select(p => p[0].Target));
        var elsewhere = pull.Party.Where(m => hit.All(h => h.Target != m.Id)).ToList();
        var crowd = pairs.Where(p => p.Count > 2).SelectMany(p => p).ToList();
        // Whoever is in two circles while standing apart from their partner strayed towards the next pair.
        var strayed = hit.GroupBy(h => h.Target).Where(g => g.Count() > 1).Select(g => pull.Get(g.Key)).OfType<Member>().Where(m => OffCross(pull, m, hit[0].T)).ToList();
        if (elsewhere.Count == 0 && strayed is [var stray])
            return FruLog.Report(pull, hit[0].T, Mechanic, $"{stray.Name} stood too close to the next pair, so their circles hit each other",
                "With fire the party takes the hit in pairs, a quarter of the way round from each other.", hit, [stray], Confidence.Likely);
        if (elsewhere.Count is 1 or 2 && alone.Count == elsewhere.Count)
        {
            var off = elsewhere.Concat(alone).Where(m => OffCross(pull, m, hit[0].T)).ToList();
            return FruLog.Report(pull, hit[0].T, Mechanic, $"{P1Log.Names(alone)} took the hit alone, and {P1Log.Names(elsewhere)} {P1Log.Were(elsewhere)} with nobody",
                $"With fire the party takes the hit in pairs, a quarter of the way round from each other. {(off.Count is 1 or 2 ? $"{P1Log.Names(off)} {P1Log.Were(off)} out of line with the other pairs." : "Nobody is named, because the log doesn't show who was out of place.")}",
                hit, off.Count is 1 or 2 ? off : [], Confidence.Likely);
        }
        return elsewhere.Count is > 0 and <= 2
            ? FruLog.Report(pull, hit[0].T, Mechanic, $"{P1Log.Names(elsewhere)} didn't share the hit with a partner{(alone.Count > 0 ? $", so {P1Log.Names(alone)} took it alone" : "")}",
                "With fire the party takes the hit in pairs.", hit, elsewhere, Confidence.Certain)
            : FruLog.Report(pull, hit[0].T, Mechanic, $"The pairs were too close together: {P1Log.Names(pull, crowd.Select(h => h.Target))} were hit by each other's",
                "With fire the party takes the hit in pairs, each pair apart from the next.", hit, [], Confidence.Likely);
    }

    // The four pairs stand a quarter turn apart, so everyone else's direction gives the four spots.
    private static bool OffCross(Pull pull, Member member, double t)
    {
        static float Quarter(Vector2 at) => MathF.Atan2(at.X, at.Y) * 4;
        if (P1Log.At(pull, member.Id, t) is not { } own) return false;
        var others = pull.Party.Where(m => m != member).Select(m => P1Log.At(pull, m.Id, t)).OfType<Vector2>().Select(Quarter).ToList();
        var cross = MathF.Atan2(others.Sum(MathF.Sin), others.Sum(MathF.Cos));
        return MathF.Abs(MathF.IEEERemainder(Quarter(own) - cross, MathF.Tau)) / 4 * 180 / MathF.PI > OffSpot;
    }
}
