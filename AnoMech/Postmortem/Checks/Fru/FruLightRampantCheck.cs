using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Six chained players take a tower each while two drop puddles, then two stacks, orbs, a tower for
// the four with the fewest stacks of Lightsteeped, and a cone at everyone. Each step adds a stack and
// the fifth one kills the party, so everyone has to come out of the last tower with three.
public sealed class FruLightRampantCheck : IMechanicCheck
{
    private const string Mechanic = "Light Rampant";
    private const string TowerKey = "fru-light-tower", FifthKey = "fru-light-fifth";
    private const uint Start = 40212, Puddle = 40218, Tower = 40213, TowerFailed = 40214, ChainBroke = 40215, FifthStack = 40216, Stack = 40217, Orb = 40219, Cone = 40188;
    private const uint Steeped = 2257, Chain = 111;
    private const float ChainLength = 25;
    private static readonly Vector2[] Towers = Enumerable.Range(0, 6).Select(i => 16 * new Vector2(MathF.Sin(i * MathF.PI / 3), MathF.Cos(i * MathF.PI / 3))).ToArray();

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.HitsOf(Start).FirstOrDefault() is not { } start || !P1Log.StillOpen(pull, start.T)) yield break;
        var t = start.T;
        foreach (var finding in new[] { Puddles(pull, t), Chains(pull, t), Stacks(pull, t), Orbs(pull, t), LastTower(pull, t), Fifth(pull, t), Cones(pull, t) })
            if (finding != null) yield return finding;
    }

    private static Finding? Puddles(Pull pull, double start)
    {
        foreach (var puddle in FruLog.Resolves(pull, start, start + 16, Puddle).Where(p => p.Count > 1 && FruLog.Counts(pull, p[0].T)))
        {
            var t = puddle[0].T;
            // The hit leaves them open to the next one, which is usually their tower.
            var died = puddle.Where(h => pull.Deaths.Any(d => d.Victim == h.Target && !P1Log.Fell(d) && d.T > t && d.T < t + 7 && DeathCause.Fatal(pull, d).Hit is { Action: Puddle or Tower } fatal && fatal.T < t + 3)).Select(h => h.Target).ToList();
            if (died.Count == 0) continue;
            var carriers = Carriers(pull, start, t + 4);
            var owner = P1Log.Members(pull, puddle.Select(h => h.Target).Where(carriers.Contains));
            var other = P1Log.Members(pull, puddle.Select(h => h.Target).Where(id => !carriers.Contains(id)));
            var members = P1Log.Members(pull, puddle.Select(h => h.Target));
            return FruLog.Report(pull, t, Mechanic,
                owner.Count == 1 && other.Count > 0 ? $"{owner[0].Name}'s puddle hit {P1Log.Names(other)}" : $"{P1Log.Names(members)} hit each other with their puddles",
                "The two players with puddles keep moving inside the towers, and nobody else can be within 6y when one drops.", puddle, members, Confidence.Certain, alsoKilled: died) is { } found
                ? found with { Until = t + 7 } : null;
        }
        return null;
    }

    private static HashSet<uint> Carriers(Pull pull, double from, double to)
        => pull.HitsOf(Puddle, from, to).GroupBy(h => h.Target).Where(g => g.Count() > 2).Select(g => g.Key).ToHashSet();

    private static Finding? Chains(Pull pull, double start)
    {
        var chains = pull.Tethers.Where(x => x.Id == Chain && x.T > start && x.T < start + 13 && Pull.IsPlayer(x.Source) && Pull.IsPlayer(x.Target)).DistinctBy(x => x.Source).ToList();
        if (chains.Count != 6 || !FruLog.Counts(pull, chains[0].T)) return null;
        var t = chains[0].T;
        var broke = pull.HitsOf(ChainBroke, t, t + 0.8).ToList();
        if (broke.Count == 0) return null;
        var spots = chains.ToDictionary(c => c.Source, c => P1Log.At(pull, c.Source, t + 0.2));
        if (spots.Values.Any(s => s == null)) return null;
        var tooShort = chains.Where(c => spots.TryGetValue(c.Target, out var other) && Vector2.Distance(spots[c.Source]!.Value, other!.Value) < ChainLength).ToList();
        if (tooShort.Count == 0) return null;
        var towers = spots.ToDictionary(s => s.Key, s => Array.FindIndex(Towers, tower => Vector2.Distance(tower, s.Value!.Value) < 5));
        var outside = P1Log.Members(pull, towers.Where(x => x.Value < 0).Select(x => x.Key));
        var swaps = outside.Count > 0 || towers.Values.Distinct().Count() < 6 ? [] : Swaps(chains, towers);
        var pairs = string.Join(" and ", tooShort.Select(c => $"{pull.NameOf(c.Source)} to {pull.NameOf(c.Target)}"));
        IReadOnlyList<Member> atFault = outside.Count is 1 or 2 ? outside : swaps.Count == 1 ? P1Log.Members(pull, [swaps[0].A, swaps[0].B]) : [];
        var summary = outside.Count is 1 or 2 ? $"{P1Log.Names(outside)} {P1Log.Were(outside)} not at a tower when the chains tightened, so they broke"
            : swaps.Count == 1 ? $"{P1Log.Names(atFault)} were at each other's towers, so the chains were too short and broke"
            : $"The chains were too short and broke: {pairs}";
        return new(t, Mechanic, summary)
        {
            Detail = $"Every chain needs at least {ChainLength}y, so no two chained players can take towers next to each other. Too short: {pairs}.{(swaps.Count == 1 && outside.Count == 0 ? " The log can't tell which of the two went wrong first." : "")}",
            AtFault = atFault, Victims = pull.Deaths.Where(d => d.T > t && d.T < t + 6).Select(d => d.Victim).Distinct().ToList(), Confidence = outside.Count is not (1 or 2) && swaps.Count == 1 ? Confidence.Likely : Confidence.Certain, Until = t + 6,
        };
    }

    // The exchanges of two players that would have made every chain long enough.
    private static List<(uint A, uint B)> Swaps(List<Tether> chains, Dictionary<uint, int> towers)
    {
        var ids = towers.Keys.ToList();
        var found = new List<(uint, uint)>();
        for (var i = 0; i < ids.Count; i++)
            for (var j = i + 1; j < ids.Count; j++)
            {
                int At(uint id) => towers[id == ids[i] ? ids[j] : id == ids[j] ? ids[i] : id];
                if (chains.All(c => Math.Abs(At(c.Source) - At(c.Target)) is > 1 and < 5)) found.Add((ids[i], ids[j]));
            }
        return found;
    }

    private static Finding? Stacks(Pull pull, double start)
    {
        var stacks = FruLog.Resolves(pull, start, start + 20, Stack).Where(s => s.Count > 0).ToList();
        if (stacks.Count != 2 || !FruLog.Counts(pull, stacks[0][0].T)) return null;
        const string rule = "The party splits north and south, four to each stack. With two stacks on one side, someone has to swap.";
        return FruLog.Uneven(pull, stacks, 4, Mechanic, rule);
    }

    private static Finding? Orbs(Pull pull, double start)
    {
        var hits = pull.HitsOf(Orb, start, start + 24).Where(h => Pull.IsPlayer(h.Target)).DistinctBy(h => h.Target).ToList();
        if (hits.Count == 0 || !P1Log.StillOpen(pull, hits[0].T)) return null;
        var members = P1Log.Members(pull, hits.Select(h => h.Target));
        // Whoever has a stack too many can only lose it by dying, and some jump off for that.
        var jumped = pull.Deaths.Where(d => members.Any(m => m.Id == d.Victim) && d.T > hits[0].T && d.T < hits[0].T + 12 && DeathCause.Fatal(pull, d) is (null, null)).Select(d => d.Victim);
        return new(hits[0].T, Mechanic, $"{P1Log.Names(members)} {P1Log.Were(members)} hit by a bursting orb")
        {
            Detail = "An orb burns out in a wide circle on every tower. Besides the damage it adds a stack of Lightsteeped, and the last tower and the cones only leave room for three.",
            AtFault = members, Victims = FruLog.KilledBy(pull, hits).Union(jumped).ToList(), Confidence = Confidence.Certain, Until = hits[0].T + 12, LeadsTo = [TowerKey, FifthKey],
        };
    }

    private static Finding? LastTower(Pull pull, double start)
    {
        if (pull.HitsOf(TowerFailed, start + 20, start + 32).FirstOrDefault() is not { } failed || !P1Log.StillOpen(pull, failed.T)) return null;
        var soak = pull.HitsOf(Tower, start + 20, start + 28).Select(h => h.Target).Distinct().ToList();
        var due = pull.Party.Where(m => !soak.Contains(m.Id) && Stacks(pull, m.Id, failed.T - 3) < 3).ToList();
        var dead = pull.Party.Where(m => pull.IsDead(m.Id, failed.T - 2)).ToList();
        var absent = due.Union(dead).ToList();
        return new(failed.T - 2, Mechanic, absent.Count > 0 && soak.Count < 4
            ? $"{P1Log.Names(absent)} {P1Log.Were(absent)} missing from the last tower{(dead.Count > 0 && due.All(dead.Contains) ? ", dead" : "")}"
            : $"Only {soak.Count} players took the last tower")
        {
            Detail = $"It needs four players, the ones with two stacks of Lightsteeped, and had {soak.Count}. It went off on everyone and left them too low for the next hit.",
            AtFault = due.Where(m => !dead.Contains(m)).ToList(), Confidence = Confidence.Certain, Key = TowerKey, Until = failed.T + 6,
            Victims = pull.Deaths.Where(d => d.T > failed.T && d.T < failed.T + 6).Select(d => d.Victim).Distinct().ToList(),
        };
    }

    private static Finding? Fifth(Pull pull, double start)
    {
        if (pull.HitsOf(FifthStack, start + 20, start + 45).FirstOrDefault() is not { } blast) return null;
        var full = pull.Party.Where(m => !pull.IsDead(m.Id, blast.T - 0.5) && Stacks(pull, m.Id, blast.T - 1.5) > 3).ToList();
        if (full.Count is 0 or > 2) return null;
        var why = pull.HitsOf(Tower, start + 20, start + 28).Any(h => full.Any(m => m.Id == h.Target)) ? " They took the last tower although they already had three stacks." : "";
        // A stack out of somebody else's puddle is as much the doing of whoever dropped it.
        var carriers = Carriers(pull, start, start + 20);
        var droppers = why != "" ? [] : P1Log.Members(pull, FruLog.Resolves(pull, start, start + 20, Puddle).Where(p => p.Any(h => full.Any(m => m.Id == h.Target) && !carriers.Contains(h.Target)))
            .SelectMany(p => p).Select(h => h.Target).Where(carriers.Contains)).Except(full).ToList();
        if (droppers.Count > 0) why = $" {P1Log.Names(full)} had been hit by a puddle that {P1Log.Names(droppers)} dropped.";
        return new(droppers.Count == 0 && why != "" ? start + 25.8 : blast.T - 1, Mechanic, $"{P1Log.Names(full)} had one stack of Lightsteeped too many, and the fifth one killed the party")
        {
            Detail = $"Everyone should have three before the cones at the end, which add one more.{why}", AtFault = [.. full, .. droppers], Confidence = droppers.Count > 0 ? Confidence.Likely : Confidence.Certain, Key = FifthKey,
            Victims = pull.Deaths.Where(d => d.T > blast.T && d.T < blast.T + 5).Select(d => d.Victim).Distinct().ToList(), Until = blast.T + 5,
        };
    }

    private static Finding? Cones(Pull pull, double start)
    {
        var cones = FruLog.Resolves(pull, start, start + 45, Cone).Where(c => c.Count > 0).ToList();
        return cones.Count > 0 && FruLog.Counts(pull, cones[0][0].T) ? FruLog.Overlap(pull, cones, Mechanic, "Eight cones at the end, one at every player, each in its own direction.") : null;
    }

    private static int Stacks(Pull pull, uint member, double t) => pull.StatusesOf(member, Steeped).Where(s => s.Gained <= t).MaxBy(s => s.Gained)?.Stacks ?? 0;
}
