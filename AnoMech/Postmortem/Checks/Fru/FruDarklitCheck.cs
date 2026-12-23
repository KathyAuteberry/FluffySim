using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Darklit Dragonsong: four players chained in a ring soak two towers while the other four take the cones,
// then two Dark Water stacks and Somber Dance.
public sealed class FruDarklitCheck : IMechanicCheck
{
    private const string Mechanic = "Darklit Dragonsong";
    private const uint Start = 40239, Chained = 2255, Chain = 110, ChainBroke = 40215, Tower = 40213, TowerFailed = 40214, Cone = 40190, Water = 40271, HasWater = 2461,
        DanceFar = 40284, DanceNear = 40285, WingsLeft = 40227, WingsRight = 40228, AkhRhai = 40238;
    // Chains held at 9.2y and broke at 8.2y.
    private const float TooShort = 9;
    // Nobody belongs this close to the line between the two groups.
    private const float Between = 3, BesideBoss = 4, AtTower = 6;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (FruLog.Struck(pull, pull.HitsOf(AkhRhai), "Akh Rhai", "Akh Rhai", "It lands where everyone stood when its cast began and keeps going off there. Move away as soon as it appears.") is { } stayed) yield return stayed;
        if (pull.HitsOf(Start).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is not { } start) yield break;
        var (from, to) = (start.T, start.T + 35);
        var chained = pull.Tethers.Where(x => x.Id == Chain && x.T > from - 1 && x.T < from + 3 && pull.Get(x.Target) != null && pull.Get(x.Source) != null).ToList();
        var ring = chained.SelectMany(x => new[] { x.Source, x.Target }).ToHashSet();

        var failed = pull.HitsOf(TowerFailed, from, to).FirstOrDefault(h => Pull.IsPlayer(h.Target));
        if (failed != null && P1Log.StillOpen(pull, failed.T)) yield return EmptyTower(pull, failed.T, ring);
        if (ring.Count == 4 && Cones(pull, FruLog.Resolves(pull, from, to, Cone).Where(r => r.Count > 0).ToList(), ring) is { } cones) yield return cones;
        if (failed == null && pull.HitsOf(ChainBroke, from, to).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is { } broke && Chains(pull, broke.T, chained) is { } chains) yield return chains;
        foreach (var wave in FruLog.Waves(pull, 1, from, to, Water))
            if (Waters(pull, wave, ring) is { } water) yield return water;
        if (FruLog.Struck(pull, pull.HitsOf(WingsLeft, from, to).Concat(pull.HitsOf(WingsRight, from, to)), Mechanic, "Hallowed Wings", "It cleaves the side of the raised wing.") is { } struck) yield return struck;
        if (Danced(pull, pull.HitsOf(DanceNear, from, to).Where(h => Pull.IsPlayer(h.Target)).ToList(), pull.HitsOf(DanceFar, from, to).FirstOrDefault(h => Pull.IsPlayer(h.Target))) is { } danced) yield return danced;
    }

    private static Finding EmptyTower(Pull pull, double t, HashSet<uint> ring)
    {
        var soaked = pull.HitsOf(Tower, t - 4, t).Select(h => h.Target).ToHashSet();
        var missing = P1Log.Members(pull, ring.Where(id => !soaked.Contains(id)));
        var deaths = missing.Count > 2 ? [] : missing.Select(m => pull.Deaths.LastOrDefault(d => d.Victim == m.Id && d.T < t - 2 && pull.IsDead(m.Id, t - 2))).OfType<Death>().ToList();
        var atFault = missing.Count > 2 ? [] : missing.Where(m => deaths.All(d => d.Victim != m.Id)).Concat(deaths.SelectMany(d => FruLog.Blamed(pull, d))).Distinct().ToList();
        return new(t - 2, Mechanic, missing.Count is > 0 and <= 2 ? $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in a tower, so it exploded" : "A tower didn't have two players in it and exploded")
        {
            Detail = $"The four chained players take the two towers, two in each.{string.Concat(deaths.Select(d => $" {FruLog.Because(pull, d)}"))}", AtFault = atFault, Victims = FruLog.DiedAfter(pull, t, 5), Confidence = deaths.Count == 0 ? Confidence.Certain : Confidence.Likely, Until = t + 5,
        };
    }

    // The cones go for the four players closest to the boss. One that catches a second player leaves both with
    // too much Lightsteeped, and that kills the party.
    private static Finding? Cones(Pull pull, List<List<Hit>> cones, HashSet<uint> ring)
    {
        if (cones.FirstOrDefault(c => c.Count > 1) is not { } shared || !P1Log.StillOpen(pull, shared[0].T)) return null;
        var t = shared[0].T;
        var dead = FruLog.DiedAfter(pull, t, 5);
        if (dead.Count < 4) return null;
        const string rule = "The four without a chain stand close to the boss, one in each direction, so that every cone hits one of them.";
        float Out(uint id) => P1Log.At(pull, id, t)?.Length() ?? 0;
        var free = pull.Party.Where(m => !ring.Contains(m.Id)).ToList();
        var nearest = ring.Min(Out);
        var far = free.Where(m => Out(m.Id) > nearest).ToList();
        if (far.Count == 1 && nearest > 0)
            return FruLog.Report(pull, t, Mechanic, $"{far[0].Name} was too far from the boss to take their cone, so it went for a chained player", $"They were {P1Log.Yalms(Out(far[0].Id))} away. {rule}", [], far, Confidence.Likely, alsoKilled: dead);
        var together = free.Where(m => shared.Any(h => h.Target == m.Id)).ToList();
        return together.Count switch
        {
            0 => null,
            1 => FruLog.Report(pull, t, Mechanic, $"{together[0].Name}'s cone also hit {P1Log.Names(pull, shared.Where(h => h.Target != together[0].Id).Select(h => h.Target))}", rule, [], together, Confidence.Likely, alsoKilled: dead),
            _ => FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(together)} stood on the same side of the boss, so one cone hit both", rule, [], together, Confidence.Certain, alsoKilled: dead),
        };
    }

    private static Finding? Chains(Pull pull, double t, List<Tether> chains)
    {
        if (!P1Log.StillOpen(pull, t)) return null;
        var pairs = chains.Select(x => (A: x.Source, B: x.Target)).Distinct().Select(x => (x.A, x.B, Length: MathF.Min(Apart(pull, x.A, x.B, t), Apart(pull, x.A, x.B, t - 0.3)))).ToList();
        // A chain also breaks when somebody holding it dies.
        if (pairs.Any(x => pull.Deaths.Any(d => (d.Victim == x.A || d.Victim == x.B) && d.T > t - 12 && d.T < t))) return null;
        var tooShort = pairs.Where(x => x.Length < TooShort).OrderBy(x => x.Length).ToList();
        if (tooShort.Count == 0) return null;
        var common = tooShort.Count > 1 ? tooShort.Select(x => new[] { x.A, x.B }).Aggregate((a, b) => a.Intersect(b).ToArray()) : [];
        var who = P1Log.Members(pull, common.Length == 1 ? common : tooShort.Count == 1 ? [tooShort[0].A, tooShort[0].B] : []);
        // They wait at the towers in the north and the south, and nobody with a chain belongs beside the boss.
        if (who.Count == 2 && who.Where(m => P1Log.At(pull, m.Id, t) is { } at && at.Length() < BesideBoss).ToList() is [var inside] && P1Log.At(pull, who.First(m => m != inside).Id, t)?.Length() > AtTower) who = [inside];
        var others = tooShort.SelectMany(x => new[] { x.A, x.B }).Except(who.Select(m => m.Id));
        var lengths = string.Join(" and ", tooShort.Select(x => $"{P1Log.Names(pull, [x.A, x.B])} were {P1Log.Yalms(x.Length)} apart"));
        return FruLog.Report(pull, t, Mechanic, who.Count == 1 ? $"{who[0].Name} came too close to {P1Log.Names(pull, others)}, so the chains broke" : $"The chains were too short and broke: {lengths}",
            $"{(who.Count == 1 ? $"{lengths}. " : "")}Chained players have to stay at least 9y apart until the chains are gone.{(who.Count == 0 ? " Nobody is named, because the log doesn't show which of each pair was in the wrong place." : "")}", [], who, Confidence.Likely, alsoKilled: FruLog.DiedAfter(pull, t, 5));
    }

    private static float Apart(Pull pull, uint a, uint b, double t) => P1Log.At(pull, a, t) is { } one && P1Log.At(pull, b, t) is { } other ? Vector2.Distance(one, other) : 99;

    // One stack belongs in the north, one in the south. When both waters start on the same side, the one
    // without a chain changes places.
    private static Finding? Waters(Pull pull, List<List<Hit>> wave, HashSet<uint> ring)
    {
        var t = wave[0][0].T;
        if (!P1Log.StillOpen(pull, t)) return null;
        var drowned = FruLog.Drowned(pull, wave);
        var holders = P1Log.Members(pull, FruLog.Holders(pull, HasWater, t));
        if (holders.Count == 2 && holders.All(m => P1Log.At(pull, m.Id, t) is not null))
        {
            if (holders.Where(m => MathF.Abs(P1Log.At(pull, m.Id, t)!.Value.Y) < Between).ToList() is [var late] && !ring.Contains(late.Id) && wave.Any(s => s.Count < 4))
            {
                var other = P1Log.At(pull, holders.First(m => m != late).Id, t)!.Value.Y;
                return FruLog.Report(pull, t, Mechanic, $"{late.Name} was still in the middle with their Dark Water, so the {(other < 0 ? "south" : "north")} group wasn't in the stack",
                    "One stack belongs in the north and one in the south. When both waters start on the same side, the one without a chain changes places.", wave.SelectMany(s => s), [late], Confidence.Likely, failed: true, alsoKilled: drowned);
            }
            bool South(Member m) => P1Log.At(pull, m.Id, t) is { Y: > 0 };
            var south = South(holders[0]);
            var without = pull.Party.Where(m => !pull.IsDead(m.Id, t) && P1Log.At(pull, m.Id, t) is not null && South(m) != south).ToList();
            if (South(holders[1]) == south && without.Count >= 3)
                return FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(holders)} both took their Dark Water to the {(south ? "south" : "north")} group, so the {(south ? "north" : "south")} had no stack",
                    "When both waters are on the same side, the one without a chain has to change places.", wave.SelectMany(s => s), holders.Where(m => !ring.Contains(m.Id)).ToList(), Confidence.Likely, failed: true, alsoKilled: drowned);
        }
        return FruLog.Counts(pull, t) ? FruLog.Costly(pull, FruLog.Uneven(pull, wave, 4, "Dark Water III", "Each of the two stacks needs exactly four players.", drowned)) : null;
    }

    // It jumps at the furthest player and then at the closest one. The same tank takes both.
    private static Finding? Danced(Pull pull, List<Hit> hits, Hit? first)
    {
        if (hits.Count == 0 || first == null || !P1Log.StillOpen(pull, hits[0].T) || FruLog.KilledBy(pull, hits).Count == 0 || pull.Get(first.Target) is not { } tank) return null;
        const string rule = "Somber Dance jumps at the furthest player and then at the closest one. One tank takes both, with their invulnerability on.";
        if (hits.Any(h => h.Target == tank.Id))
            return FruLog.Report(pull, hits[0].T, "Somber Dance", $"{tank.Name} took the second hit without an invulnerability", rule, hits, [tank], Confidence.Likely);
        return FruLog.Report(pull, hits[0].T, "Somber Dance", $"{tank.Name} was not the closest for the second hit, so it went for {P1Log.Names(pull, hits.Select(h => h.Target))}", rule, hits, tank.IsTank ? [tank] : [], Confidence.Likely);
    }
}
