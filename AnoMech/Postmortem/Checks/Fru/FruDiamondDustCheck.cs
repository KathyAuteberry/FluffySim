using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A kick close in or far out while four players take cones and four drop stars, a knockback, two
// moving stacks of four, and a slide on ice into the safe side of two cleaves.
public sealed class FruDiamondDustCheck : IMechanicCheck
{
    private const string Mechanic = "Diamond Dust";
    private const uint DiamondDust = 40197, Cone = 40206, Star = 40199, StarMark = 345, Icicle = 40198, StarCross = 40201, StarCircle = 40200,
        Knockback = 40207, Stack = 40209;

    // With the kick far out the stars go to the edge and the cones stay inside of this.
    private const float StarsOut = 17, ConesIn = 18.5f;

    private static readonly Dictionary<uint, string> Cleaves = new() { [40193] = "Twin Stillness", [40196] = "Twin Stillness", [40194] = "Twin Silence", [40195] = "Twin Silence" };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.HitsOf(DiamondDust).FirstOrDefault() is not { } start || !P1Log.StillOpen(pull, start.T)) yield break;
        var end = start.T + 45;
        foreach (var finding in Baits(pull, start.T)) yield return finding;
        if (FruLog.Struck(pull, pull.HitsOf(Icicle, start.T, end), Mechanic, "Icicle Impact", "The ice falls in circles, first on one pair of opposite spots and then on the others.") is { } ice) yield return ice;
        if (FruLog.Struck(pull, pull.HitsOf(StarCross, start.T, end).Concat(pull.HitsOf(StarCircle, start.T, end)), Mechanic, "a Frigid Needle", "Every dropped star bursts into a circle and an eight-way cross.") is { } star) yield return star;
        if (pull.HitsOf(Knockback, start.T, end).FirstOrDefault() is { } push
            && FruLog.KnockedOff(pull, push, Mechanic, "Heavenly Strike pushes everyone 12y away from the middle, so stand close to it.") is { } off) yield return off;
        if (Stacks(pull, start.T) is { } stacks) yield return stacks;

        var cleaves = pull.Hits.Where(h => Cleaves.ContainsKey(h.Action) && h.T > start.T && h.T < end).ToList();
        if (cleaves.Count > 0 && FruLog.Struck(pull, cleaves, Mechanic, $"{Cleaves[cleaves[0].Action]} after the slide on the ice",
                "The clone cleaves three quarters of the arena on one side and then the last quarter: first stand where it hits second, then slide across.") is { } cleaved) yield return cleaved;
    }

    private static IEnumerable<Finding> Baits(Pull pull, double start)
    {
        var cones = FruLog.Resolves(pull, start, start + 13, Cone).Where(c => c.Count > 0).ToList();
        if (cones.Count == 0 || !FruLog.Counts(pull, cones[0][0].T)) yield break;
        var t = cones[0][0].T;
        var marked = pull.Markers.Where(m => m.Id == StarMark && m.T > start && m.T < start + 13).Select(m => m.Target).ToHashSet();
        var stars = pull.HitsOf(Star, start, start + 14).ToList();
        var both = P1Log.Members(pull, cones.SelectMany(c => c).Select(h => h.Target).Where(marked.Contains));
        var aimed = P1Log.Members(pull, cones.Where(c => c.Count == 1).Select(c => c[0].Target).Where(marked.Contains));
        var left = pull.Party.Where(m => !marked.Contains(m.Id) && cones.All(c => c.All(h => h.Target != m.Id))).ToList();
        if (marked.Count == 4 && aimed.Count == 1 && left.Count == 1)
        {
            float Out(Member m) => P1Log.At(pull, m.Id, t)?.Length() ?? 0;
            if (Out(left[0]) > ConesIn && Out(aimed[0]) > StarsOut)
            {
                if (FruLog.Report(pull, t, Mechanic, $"{left[0].Name} stood too far out to take their cone, so it went for {aimed[0].Name}, who had a star as well",
                        $"The cones go at the four players closest to the kick, and those hit by one can't take a star too. {left[0].Name} had no star and stood out at the edge like the ones who did{Distances(pull, t, left[0], aimed[0])}.",
                        cones.SelectMany(c => c).Concat(stars), [left[0]], Confidence.Likely) is { } late) yield return late with { Until = t + 6 };
                yield break;
            }
            if (FruLog.Report(pull, t, Mechanic, $"{aimed[0].Name} took a cone meant for {left[0].Name}, and then their own star as well",
                    $"The cones go at the four players closest to the kick, and those hit by one can't take a star too. {aimed[0].Name} had a star and was closer{Distances(pull, t, aimed[0], left[0])}.",
                    cones.SelectMany(c => c).Concat(stars), [aimed[0], left[0]], Confidence.Certain) is { } swapped) yield return swapped with { Until = t + 6 };
            yield break;
        }
        var together = cones.SelectMany(c => c).Concat(stars).ToList();
        if (both.Count > 0 && P1Log.KilledBy(pull, together) is { Count: > 0 } killed && killed.Any(id => both.Any(m => m.Id == id)))
        {
            var off = OffSpot(pull, start, t, cones, marked);
            yield return FruLog.Report(pull, t, Mechanic, off.Count == 1 && !both.Contains(off[0]) ? $"{off[0].Name}'s cone also hit {P1Log.Names(both)}, who had a star as well" : $"{P1Log.Names(both)} {P1Log.Were(both)} hit by a cone and by a star",
                $"{(off.Count == 0 ? "Nobody is named, because the log doesn't show who was out of place. " : $"{P1Log.Names(off)} {P1Log.Were(off)} still where the {(off.All(m => marked.Contains(m.Id)) ? "cones" : "stars")} go. ")}Four players take a cone and the other four a star. A cone hits everyone in its way, so the stars need to be out of line with the cone players.", together, off, off.Count == 0 ? Confidence.Certain : Confidence.Likely)! with { Until = t + 6 };
        }
        else if (FruLog.Overlap(pull, cones, Mechanic, "Four cones go at the four closest players, each in its own direction.") is { } overlap) yield return overlap;
        else if (FruLog.Overlap(pull, FruLog.Resolves(pull, start, start + 14, Star), Mechanic, "The four marked players each drop their star alone.") is { } close) yield return close;
    }

    // The first icicles leave one set of four directions to the cones, and the stars go between them.
    private static List<Member> OffSpot(Pull pull, double start, double t, List<List<Hit>> cones, HashSet<uint> marked)
    {
        if (pull.HitsOf(Icicle, start, t + 4).FirstOrDefault(h => h.SourceAt is not null) is not { SourceAt: { } ice }) return [];
        bool WithCones(uint id) => P1Log.At(pull, id, t) is { } at && FruLog.Octant(at) % 2 == FruLog.Octant(ice) % 2;
        var crossed = cones.Where(c => c.Any(h => marked.Contains(h.Target))).SelectMany(c => c).Select(h => h.Target).Distinct().ToList();
        var stars = crossed.Where(id => marked.Contains(id) && WithCones(id)).ToList();
        return P1Log.Members(pull, stars.Count > 0 ? stars : crossed.Where(id => !marked.Contains(id) && !WithCones(id)));
    }

    private static string Distances(Pull pull, double t, Member closer, Member further)
        => P1Log.At(pull, closer.Id, t) is { } a && P1Log.At(pull, further.Id, t) is { } b ? $": {P1Log.Yalms(a.Length())} from the middle against {P1Log.Yalms(b.Length())}" : "";

    private static float Apart(Pull pull, Member a, Member b, double t) => P1Log.At(pull, a.Id, t) is { } one && P1Log.At(pull, b.Id, t) is { } other ? Vector2.Distance(one, other) : 99;

    // Three in a stack is enough, but both stacks on the same players is not.
    private static Finding? Stacks(Pull pull, double start)
    {
        foreach (var wave in FruLog.Waves(pull, 0.8, start, start + 40, Stack))
        {
            var t = wave[0][0].T;
            if (wave.Count != 2 || !FruLog.Counts(pull, t)) return null;
            var twice = wave[0].Select(h => h.Target).Intersect(wave[1].Select(h => h.Target)).ToList();
            if (twice.Count == 0)
            {
                if (wave.FirstOrDefault(w => w.Count <= 2 && P1Log.KilledBy(pull, w).Count > 0) is not { } few) continue;
                var missing = pull.Party.Where(m => wave.All(w => w.All(h => h.Target != m.Id))).ToList();
                // The other three of the four are still together.
                var apart = few.Count == 1 && missing.Count == 3 && missing.All(m => missing.All(o => Apart(pull, m, o, t) < 6)) ? P1Log.Members(pull, few.Select(h => h.Target)) : [];
                return FruLog.Report(pull, t, "Sinbound Holy", apart.Count > 0 ? $"{P1Log.Names(apart)} moved away from the rest of their group and was alone in the stack" : $"{P1Log.Names(pull, few.Select(h => h.Target))} {(few.Count == 1 ? "was" : "were")} left alone in the stack",
                    $"The group has to stay together while the stack moves. {(apart.Count > 0 ? $"{P1Log.Names(missing)} were still together." : $"{P1Log.Names(missing)} {P1Log.Were(missing)} outside it.")}{(apart.Count == 0 ? " Nobody is named, because the log doesn't show who went the wrong way." : "")}", few, apart, apart.Count == 0 ? Confidence.Certain : Confidence.Likely);
            }
            var healers = P1Log.Members(pull, twice).Where(m => m.IsHealer).ToList();
            var hits = wave.SelectMany(w => w).ToList();
            return healers.Count == 2
                ? FruLog.Report(pull, t, "Sinbound Holy", $"{P1Log.Names(healers)} were in the same group, so it took both stacks", "Each healer gets a stack, so each group of four needs exactly one healer.", hits, healers, Confidence.Certain)
                : FruLog.Report(pull, t, "Sinbound Holy", $"The two stacks were too close together and hit {twice.Count} players twice", "The groups walk away from each other and stay on opposite sides. Nobody is named, because the log doesn't show which group went the wrong way.", hits, [], Confidence.Certain);
        }
        return null;
    }
}
