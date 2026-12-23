using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Reading Futures Rewritten out of a pull, shared by its checks.
internal static class FruLog
{
    public const uint Territory = 1238;
    // A party restarts at most this long after the mistake it restarts over.
    private const double RestartAfter = 20;
    // A lethal hit's death line follows it by up to three seconds.
    private const double DeathDelay = 4;

    // Attacks that push the party without hurting it.
    public static readonly HashSet<uint> Knockbacks = [40162, 40130];

    // When the party began jumping off over something that went wrong at t.
    public static double? Restart(Pull pull, double t)
        => DeathCause.GaveUpAt(pull) is { } gaveUp && gaveUp > t - 0.5 && gaveUp < t + RestartAfter ? gaveUp : null;

    // Whether anything at t can still have decided the pull and the strategy's head counts apply.
    public static bool Counts(Pull pull, double t) => P1Log.StillOpen(pull, t) && P1Log.FullParty(pull, t);

    public static List<List<Hit>> Resolves(Pull pull, double from, double to, params uint[] actions)
        => pull.Hits.Where(h => h.T >= from && h.T <= to && actions.Contains(h.Action)).GroupBy(h => (h.Seq, h.Source, h.Action))
            .Select(g => g.Where(h => Pull.IsPlayer(h.Target)).ToList()).ToList();

    // Resolves that belong to one moment.
    public static List<List<List<Hit>>> Waves(Pull pull, double gap, double from, double to, params uint[] actions)
    {
        var waves = new List<List<List<Hit>>>();
        foreach (var resolve in Resolves(pull, from, to, actions).Where(r => r.Count > 0).OrderBy(r => r[0].T))
            if (waves.Count > 0 && resolve[0].T - waves[^1][0][0].T < gap) waves[^1].Add(resolve); else waves.Add([resolve]);
        return waves;
    }

    // A mistake that killed somebody, or that made the party restart when `failed` says the mechanic itself broke.
    // Null when it cost nothing.
    public static Finding? Report(Pull pull, double t, string mechanic, string summary, string detail, IEnumerable<Hit> hits,
        IReadOnlyList<Member> atFault, Confidence confidence, bool failed = false, IEnumerable<uint>? alsoKilled = null)
    {
        var killed = P1Log.KilledBy(pull, hits).Union(alsoKilled ?? []).ToList();
        var restart = failed && Restart(pull, t) != null;
        if (killed.Count == 0 && !restart) return null;
        return new(t, mechanic, summary)
        {
            Detail = detail, AtFault = atFault, Victims = killed, Confidence = confidence, Until = t + DeathDelay,
            MechanicFailed = restart, LeadsTo = restart ? [Judge.ResetKey] : [],
        };
    }

    // Two circles meant for one player each, and somebody stood in more than their own.
    public static Finding? Overlap(Pull pull, List<List<Hit>> resolves, string mechanic, string each)
    {
        var shared = resolves.Where(r => r.Count > 1 && P1Log.KilledBy(pull, r).Count > 0).ToList();
        if (shared.Count == 0) return null;
        var close = P1Log.Members(pull, shared.SelectMany(r => r).Select(h => h.Target));
        return Report(pull, shared[0][0].T, mechanic, $"{P1Log.Names(close)} stood too close together and hit each other",
            each, shared.SelectMany(r => r), close.Count <= 3 ? close : [], close.Count == 2 ? Confidence.Certain : Confidence.Likely);
    }

    // Stacks that need a fixed number of players each.
    public static Finding? Uneven(Pull pull, List<List<Hit>> stacks, int needed, string mechanic, string rule)
    {
        if (stacks.Count == 0 || stacks.All(s => s.Count == needed)) return null;
        var t = stacks[0][0].T;
        var hit = stacks.SelectMany(s => s).Select(h => h.Target).ToList();
        var twice = P1Log.Members(pull, hit.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key));
        var missing = pull.Party.Where(m => !hit.Contains(m.Id)).ToList();
        var counts = string.Join(" and ", stacks.Select(s => s.Count).OrderDescending());
        var all = stacks.SelectMany(s => s).ToList();
        if (missing.Count is > 0 and <= 3)
            return Report(pull, t, mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in a stack", rule, all, missing, Confidence.Certain, failed: true);
        if (twice.Count is > 0 and <= 2)
            return Report(pull, t, mechanic, $"{P1Log.Names(twice)} {P1Log.Were(twice)} hit by both stacks", rule, all, twice, Confidence.Certain, failed: true);
        return Report(pull, t, mechanic, twice.Count > 0 ? $"The stacks were too close together, so {twice.Count} players were hit by both" : $"The stacks were uneven: {counts} players", rule, all, [], Confidence.Certain, failed: true);
    }

    // Somebody in an attack nobody is supposed to be hit by.
    public static Finding? Struck(Pull pull, IEnumerable<Hit> hits, string mechanic, string where, string rule, bool certain = true)
    {
        var deadly = hits.Where(h => Pull.IsPlayer(h.Target) && P1Log.Killed(pull, h)).DistinctBy(h => h.Target).ToList();
        if (deadly.Count == 0) return null;
        var members = P1Log.Members(pull, deadly.Select(h => h.Target));
        return Report(pull, deadly[0].T, mechanic, $"{P1Log.Names(members)} stood in {where}", rule, deadly, members, certain ? Confidence.Certain : Confidence.Likely);
    }

    // Players a knockback carried over the edge.
    public static Finding? KnockedOff(Pull pull, Hit push, string mechanic, string rule)
    {
        if (Judge.Collapse(pull) is not { } collapse) return null;
        var off = pull.Deaths.Where(d => pull.Get(d.Victim) != null && d.T >= collapse.T - 0.05 && d.T > push.T && d.T < push.T + 5 && P1Log.Fell(d)
                                         && P1Log.LeftPlatform(pull, d) is var left && left >= push.T && (left < push.T + 2.5 || left >= d.T)).Select(d => d.Victim).Distinct().ToList();
        if (off.Count == 0) return null;
        var members = P1Log.Members(pull, off);
        return Report(pull, push.T, mechanic, $"{P1Log.Names(members)} {P1Log.Were(members)} knocked off the arena", rule, [], members, Confidence.Certain, alsoKilled: off) is { } found
            ? found with { Until = push.T + 5 } : null;
    }

    public static float Degrees(Vector2 a, Vector2 b)
        => a.Length() < 0.01f || b.Length() < 0.01f ? 0 : MathF.Acos(Math.Clamp(Vector2.Dot(a, b) / (a.Length() * b.Length()), -1f, 1f)) * 180f / MathF.PI;
}
