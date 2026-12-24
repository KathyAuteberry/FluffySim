using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Norms;

public enum Oddity { NeverSeen, HitsNonTank, TooManyPerResolve, TooFewPlayers, TooManyPlayers, ResolveCount }

public sealed record Deviation(Volley Volley, string Key, Oddity Kind, int Usual, int Actual, string Text);

// Compares a pull with what clean passages of the same moment look like. It knows no mechanic, so it
// can say that something was off but hardly ever who did it.
public static class NormCheck
{
    private const int WellKnown = 20;
    private const double Together = 2.5;

    // The norms come from Mana parties. How many share the second Akh Morn is a party's own choice, and with it
    // who gets the statuses it leaves.
    private static readonly HashSet<(uint Territory, uint Id, bool IsStatus)> OnlyInMana =
        [(1238, 40248, false), (1238, 40303, false), (1238, 0x1040, true), (1238, 0x1041, true)];

    public static IEnumerable<Deviation> Deviations(PullDigest digest, NormSet norms, string? strategy = null)
    {
        // A boss that casts something is following its script, however rarely a pull lasts long enough to see it.
        var cast = digest.Casts.Select(c => c.Action).ToHashSet();
        foreach (var (volley, key) in NormSet.Align(digest, norms.Anchors.Keys))
        {
            if (strategy != PullContext.ManaGroup && OnlyInMana.Contains((norms.Territory, volley.Id, volley.IsStatus))) continue;
            // With somebody down, targets shift and stacks come up short on their own.
            if (!volley.AllUp || Judged(volley, key, norms) is not { } found) continue;
            if (found.Kind == Oddity.NeverSeen && !volley.IsStatus && cast.Contains(volley.Id)) continue;
            yield return new(volley, key, found.Kind, found.Usual, found.Actual, Describe(volley, found.Kind, found.Usual, found.Actual));
        }
    }

    public static IEnumerable<Finding> Check(Pull pull, IReadOnlyList<Deviation> odd)
    {
        var groups = new List<List<Deviation>>();
        foreach (var d in odd)
            if (groups.Count > 0 && d.Volley.T - groups[^1][0].Volley.T <= Together) groups[^1].Add(d); else groups.Add([d]);
        foreach (var group in groups)
            if (ToFinding(pull, group) is { } finding) yield return finding;
    }

    private static (Oddity Kind, int Usual, int Actual)? Judged(Volley v, string key, NormSet norms)
    {
        // Something no pull has shown at all is a pet or a new job action, not a failed mechanic.
        if (!norms.Actions.TryGetValue(NormSet.ActionKey(v.Phase, v.Id, v.IsStatus), out var action)) return null;
        if (action.Clean == 0)
            return v.Players > 0 && norms.Anchors.GetValueOrDefault(NormSet.AnchorOf(key)) >= WellKnown ? (Oddity.NeverSeen, 0, v.Players) : null;
        if (!norms.Moments.TryGetValue(key, out var norm)) return null;
        if (norm.NonTanks is { Usual: 0 } d && norm.Players is { Usual: > 0 } && d.IsOdd(v.NonTanks)) return (Oddity.HitsNonTank, 0, v.NonTanks);
        if (norm.MostPerResolve is { } m && v.MostPerResolve > m.Usual && m.IsOdd(v.MostPerResolve)) return (Oddity.TooManyPerResolve, m.Usual, v.MostPerResolve);
        if (norm.Players is { } p && p.IsOdd(v.Players)) return (v.Players < p.Usual ? Oddity.TooFewPlayers : Oddity.TooManyPlayers, p.Usual, v.Players);
        if (norm.Resolves is { } r && !v.IsStatus && r.IsOdd(v.Resolves)) return (Oddity.ResolveCount, r.Usual, v.Resolves);
        return null;
    }

    private static Finding? ToFinding(Pull pull, List<Deviation> group)
    {
        var lead = group.OrderBy(d => d.Volley.IsStatus).ThenBy(d => d.Volley.T).ThenBy(d => d.Kind).First();
        var struck = Struck(pull, lead);
        var direct = KilledDirectly(pull, lead, struck);
        // Auto-attacks and other unnamed hits wander with aggro.
        if (lead.Volley.Name.StartsWith("unknown_", StringComparison.Ordinal) && !direct) return null;
        var names = Names(pull, struck);
        var name = Title(lead.Volley);
        var summary = lead.Kind switch
        {
            Oddity.NeverSeen => $"hit {names}, which never happens when the mechanic goes right",
            Oddity.HitsNonTank => $"normally hits only tanks, but this one hit {names}",
            Oddity.TooManyPerResolve when lead.Usual == 0 => $"normally hits nobody, but this one hit {names}",
            Oddity.TooManyPerResolve => $"normally hits {Players(lead.Usual)} per cast, but this one hit {lead.Actual}{(struck.Count > 4 ? "" : $": {names}")}",
            Oddity.TooFewPlayers when lead.Usual == 8 && struck.Count is 6 or 7 => $"{Count(lead)}, not {Names(pull, pull.Party.Select(m => m.Id).Except(struck).ToList())}",
            _ => $"{Count(lead)}{(struck.Count is > 0 and < 5 ? $": {names}" : "")}",
        };
        // Too few in a stack or a tower hurts whoever stood in it as well as whoever is missing.
        var everyone = lead.Kind is Oddity.TooFewPlayers or Oddity.ResolveCount;
        return new(lead.Volley.T, name, summary)
        {
            Victims = everyone ? pull.Party.Select(m => m.Id).ToList() : struck,
            Confidence = direct ? Confidence.Likely : Confidence.Possible,
            Impact = Impact.Kills,
            // A hit too many is healed or it isn't; a status too many can undo a mechanic much later.
            Until = lead.Volley.T + (group.Any(d => d.Volley.IsStatus) ? 25 : 8),
            FromNorms = true,
            Evidence = group.Where(d => d != lead).Take(2).Select(d => new Evidence(d.Volley.T, d.Text + ".")).ToList(),
        };
    }

    // Too many in one hit, and it killed one of them at once: that much needs no knowledge of the mechanic.
    private static bool KilledDirectly(Pull pull, Deviation lead, List<uint> struck)
        => lead.Kind is Oddity.HitsNonTank or Oddity.TooManyPerResolve && !lead.Volley.IsStatus && Judge.Collapse(pull) is { } first && struck.Contains(first.Victim)
           && DeathCause.Fatal(pull, first).Hit is { } fatal && fatal.Action == lead.Volley.Id && PullDigest.SameMoment(lead.Volley.T, fatal.T);

    private static List<uint> Struck(Pull pull, Deviation d)
    {
        if (d.Volley.IsStatus)
            return PullDigest.EnemyStatuses(pull).Where(s => s.Status == d.Volley.Id && PullDigest.SameMoment(d.Volley.T, s.Gained)).Select(s => s.Target).Distinct().ToList();
        var hits = PullDigest.EnemyHits(pull).Where(h => h.Action == d.Volley.Id && PullDigest.SameMoment(d.Volley.T, h.T) && Pull.IsPlayer(h.Target)).ToList();
        if (d.Kind == Oddity.HitsNonTank) return hits.Select(h => h.Target).Distinct().Where(id => pull.Get(id) is { IsTank: false }).ToList();
        if (d is { Kind: Oddity.TooManyPerResolve, Usual: > 0 }) return hits.GroupBy(h => (h.Seq, h.Source)).MaxBy(g => g.Count())!.OrderBy(h => h.TargetIndex).Select(h => h.Target).ToList();
        return hits.Select(h => h.Target).Distinct().ToList();
    }

    private static string Describe(Volley v, Oddity kind, int usual, int actual) => kind switch
    {
        Oddity.NeverSeen => $"{Title(v)} hit {Players(actual)}; clean pulls never show it",
        Oddity.HitsNonTank => $"{Title(v)} normally hits only tanks; this one hit {Players(actual)} besides",
        Oddity.TooManyPerResolve => $"{Title(v)} normally hits {Players(usual)} per cast; one hit {actual}",
        _ => $"{Title(v)} {Count(v, kind, usual, actual)}",
    };

    private static string Count(Deviation d) => Count(d.Volley, d.Kind, d.Usual, d.Actual);
    private static string Count(Volley v, Oddity kind, int usual, int actual) => kind == Oddity.ResolveCount
        ? $"normally goes off {(usual == 1 ? "once" : $"{usual} times")}, but this time {(actual < usual ? "only " : "")}{(actual == 1 ? "once" : $"{actual} times")}"
        : $"normally {(v.IsStatus ? "goes to" : "hits")} {Players(usual)}, but this time {(actual < usual ? "only " : "")}{actual}";

    private static string Title(Volley v) => v.Name == "" || v.Name.StartsWith("unknown_", StringComparison.Ordinal) ? "An unnamed attack" : char.ToUpperInvariant(v.Name[0]) + v.Name[1..];
    private static string Players(int count) => count switch { 0 => "nobody", 1 => "1 player", _ => $"{count} players" };

    private static string Names(Pull pull, List<uint> ids) => ids.Count switch
    {
        0 => "nobody",
        > 4 => $"{ids.Count} players",
        1 => pull.NameOf(ids[0]),
        _ => string.Join(", ", ids[..^1].Select(pull.NameOf)) + " and " + pull.NameOf(ids[^1]),
    };
}
