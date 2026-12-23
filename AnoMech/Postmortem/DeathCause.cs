using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Norms;

namespace AnoMech.Postmortem;

// Fell: no attack took them. GaveUp: one of a string of falls that ended the pull. Enrage: the boss wasn't beaten in time.
public enum DeathKind { Unknown, Hit, DamageOverTime, Ally, Fell, GaveUp, Enrage }

// Text is one sentence about what killed the player, never about whose mistake it was.
public sealed record DeathReason(Death Death, DeathKind Kind, string Text)
{
    public Hit? Hit { get; init; }
}

public static class DeathCause
{
    private const double Pending = 1.5;

    // When the party stopped trying: from here on it walks off the arena, and those deaths mean nothing.
    public static double? GaveUpAt(Pull pull)
    {
        if (pull.Outcome != Outcome.Wipe) return null;
        var falls = pull.Deaths.Where(d => pull.Get(d.Victim) != null && Fatal(pull, d) is (null, null)).OrderBy(d => d.T).ToList();
        foreach (var fall in falls)
        {
            var standing = pull.Party.Count(m => !pull.IsDead(m.Id, fall.T - 0.05));
            if (standing > 0 && falls.Count(f => f.T >= fall.T && f.T <= fall.T + 12) >= Math.Min(3, standing) && (pull.WipeAt ?? pull.Length) - fall.T < 40
                && (standing >= 3 || pull.Deaths.Any(d => d.T < fall.T && d.T > fall.T - 40))) return fall.T;
        }
        return null;
    }

    // What the pull's first death says about it. An attack may have taken someone's HP before the first
    // one jumped, although the game reports that death later.
    public static DeathReason? First(Pull pull, Death? first, IReadOnlyList<Deviation> odd, NormSet? norms)
    {
        if (first == null) return null;
        if (norms != null && Enrage(pull, norms, first.T) is { } enrage)
            return new(first, DeathKind.Enrage, $"The party ran out of time: {enrage.Name} at {ReportText.Clock(enrage.T)} is the enrage");
        var struck = Fatal(pull, first) is (null, null)
            ? pull.Deaths.FirstOrDefault(d => d.T > first.T && d.T < first.T + 4 && pull.Get(d.Victim) != null && Fatal(pull, d).Hit is { } hit && hit.T <= first.T)
            : null;
        return Explain(pull, struck ?? first, odd, norms);
    }

    // A cast nobody ever saw land and lived, landing as the party goes down.
    private static (double T, string Name)? Enrage(Pull pull, NormSet norms, double collapse)
    {
        foreach (var cast in pull.Casts.Where(c => pull.IsEnemy(c.Source)))
            if (collapse > cast.T + cast.Duration - 6 && collapse < cast.T + cast.Duration + 8 && Norm(norms, cast.Action) is { Clean: 0, Bad: > 0 }) return (cast.T + cast.Duration, cast.Name);
        return null;
    }

    public static DeathReason Explain(Pull pull, Death death, IReadOnlyList<Deviation> odd, NormSet? norms)
    {
        var name = pull.NameOf(death.Victim);
        var at = ReportText.Clock(death.T);
        var (hit, tick) = Fatal(pull, death);
        if (hit == null && tick == null)
        {
            if (GaveUpAt(pull) is { } gaveUp && death.T >= gaveUp) return new(death, DeathKind.GaveUp, $"{name} dropped off the arena at {at} along with the others");
            if (death.Killer is not (0 or 0xE0000000)) return new(death, DeathKind.Unknown, $"{name} was knocked out by {death.KillerName} at {at}");
            var push = pull.Hits.LastOrDefault(h => h.Target == death.Victim && pull.IsEnemy(h.Source) && h.T <= death.T && h.T > death.T - 5);
            return new(death, DeathKind.Fell, $"{name} fell off the arena at {at}{(push == null ? "" : $", {Seconds(death.T - push.T)} after {Attack(pull, push)} hit them")}");
        }
        if (hit == null) return new(death, DeathKind.DamageOverTime, $"{name} died at {at} to damage over time{(Pull.IsPlayer(tick!.Source) || tick.SourceName == "" ? "" : $" from {tick.SourceName}")}, with {Percent(tick.HpBefore, tick.MaxHp)} HP left");
        if (Pull.IsPlayer(hit.Source))
        {
            var confused = pull.Statuses.Any(s => s.Target == hit.Source && s.Name is "Confused" or "混乱" && s.ActiveAt(hit.T));
            return new(death, DeathKind.Ally, $"{name} was killed at {at} by {hit.SourceName}{(confused ? ", who was confused and attacking the party" : "")}") { Hit = hit };
        }
        return new(death, DeathKind.Hit, $"{name} died to {Attack(pull, hit)} at {at}{Because(pull, death, hit, odd, norms)}") { Hit = hit };
    }

    private static string Because(Pull pull, Death death, Hit hit, IReadOnlyList<Deviation> odd, NormSet? norms)
    {
        var reasons = new List<string>();
        var usual = Usual(pull, hit, norms);
        var share = hit.MaxHp > 0 ? 100.0 * hit.Damage / hit.MaxHp : 0;
        var struck = pull.Hits.Where(h => h.Seq == hit.Seq && h.Source == hit.Source && h.Action == hit.Action && Pull.IsPlayer(h.Target)).OrderBy(h => h.TargetIndex).ToList();
        var deviation = odd.FirstOrDefault(d => !d.Volley.IsStatus && d.Volley.Id == hit.Action && PullDigest.SameMoment(d.Volley.T, hit.T));

        var others = struck.Where(h => h.Target != hit.Target).DistinctBy(h => h.Target).ToList();

        // Of several casts at once, the one that killed may not be the one that hit too many.
        if (deviation is { Kind: Oddity.TooManyPerResolve, Usual: > 0 } && others.Count >= deviation.Usual)
            reasons.Add($"it hit {others.Count + 1} players instead of {deviation.Usual}{(others.Count > 3 ? "" : $", the other{(others.Count > 1 ? "s" : "")} being {Names(pull, others)}")}");
        else if (deviation is { Kind: Oddity.HitsNonTank } && pull.Get(hit.Target) is { IsTank: false }) reasons.Add("it is meant for a tank");
        else if (deviation is { Kind: Oddity.TooManyPerResolve, Usual: 0 }) reasons.Add("it normally hits nobody");
        else if (deviation is { Kind: Oddity.TooFewPlayers }) reasons.Add($"it hit only {deviation.Actual} player{(deviation.Actual == 1 ? "" : "s")} instead of {deviation.Usual}");
        else if (deviation is { Kind: Oddity.NeverSeen }) reasons.Add("it only goes off when a mechanic has failed");

        var burst = pull.Hits.Where(h => h.Target == hit.Target && h != hit && h.Damage > 0 && h.T <= hit.T && h.T > hit.T - Pending && pull.IsEnemy(h.Source)).ToList();
        var atOnce = burst.LastOrDefault(h => h.T > hit.T - 0.4 && h.Action != hit.Action) ?? burst.LastOrDefault(h => h.T > hit.T - 0.4);
        if (atOnce != null && share >= 100) reasons.Add($"they took {(atOnce.Action == hit.Action ? "it twice" : $"{Attack(pull, atOnce)} as well")} at the same moment");
        else if (Vulnerability(pull, hit) is { } vulnerability) reasons.Add(vulnerability);

        var missing = hit.MaxHp > 0 && hit.HpBefore < hit.MaxHp * 0.8;
        if (atOnce != null && share >= 100) { }
        else if (hit.Damage < hit.HpBefore && burst.Count > 0) reasons.Add(burst[^1].Action == hit.Action ? "it hit them more than once" : $"it came on top of {Attack(pull, burst[^1])}");
        else if (missing && share < 110)
            reasons.Add($"they had only {Percent(hit.HpBefore, hit.MaxHp)} HP left{(Unhealed(pull, hit) is { } since ? $", with no healing for {Seconds(since)}" : "")}");

        if (reasons.Count == 0 && share >= 100)
            reasons.Add(usual is { } u && u[0] < 100 && share > u[1] * 1.2
                ? share > 200 ? $"it hit for far more than its usual {u[0]}% of max HP" : $"it hit for {share:F0}% of their max HP instead of the usual {u[0]}%, so mitigation was probably missing"
                : share > 300 ? "nobody survives a hit that size" : $"it hit for {share:F0}% of their max HP, so a shield or mitigation was missing");

        // In a full wipe the individual circumstances no longer matter.
        var together = pull.Deaths.Count(d => d.Victim != death.Victim && Math.Abs(d.T - death.T) < 3 && Fatal(pull, d).Hit?.Action == hit.Action);
        var text = reasons.Count == 0 ? "" : ": " + string.Join(", and ", reasons.Take(2));
        if (share < 150 && hit.Damage > hit.HpBefore) text += $" ({ReportText.Number(hit.Damage - hit.HpBefore)} too much)";
        return together > 0 ? $"{text} ({together} other{(together > 1 ? "s" : "")} died to it as well)" : text;
    }

    private static int[]? Usual(Pull pull, Hit hit, NormSet? norms)
    {
        if (norms == null) return null;
        var norm = Norm(norms, hit.Action);
        return pull.Get(hit.Target)?.IsTank == true ? norm?.TankShare : norm?.OtherShare;
    }

    private static ActionNorm? Norm(NormSet norms, uint action)
    {
        var suffix = $"/{action:X}";
        return norms.Actions.FirstOrDefault(a => a.Key.EndsWith(suffix, StringComparison.Ordinal)).Value;
    }

    private static string? Vulnerability(Pull pull, Hit hit)
    {
        var span = pull.Statuses.Where(s => s.Target == hit.Target && IsVulnerability(s.Name) && s.ActiveAt(hit.T - 0.1) && s.Gained < hit.T - 0.3).MaxBy(s => s.Gained);
        if (span == null) return null;
        var from = pull.Hits.LastOrDefault(h => h.Target == hit.Target && pull.IsEnemy(h.Source) && h.T <= span.Gained && h.T > span.Gained - 1.5);
        return $"they still had {span.Name}{(from == null || from.Action == hit.Action ? "" : $" from {Attack(pull, from)}")}";
    }

    internal static bool IsVulnerability(string status)
        => status.Contains("Vulnerability Up", StringComparison.Ordinal) || status.Contains("Resistance Down", StringComparison.Ordinal)
           || status.Contains("耐性低下", StringComparison.Ordinal) || status.Contains("被ダメージ上昇", StringComparison.Ordinal)
           || (status.StartsWith('被') && status.Contains("ダメージ増加", StringComparison.Ordinal));

    // Seconds without any HP gained before the hit, when long enough to matter.
    private static double? Unhealed(Pull pull, Hit hit)
    {
        if (!pull.Health.TryGetValue(hit.Target, out var track)) return null;
        double since = 0;
        for (var i = 1; i < track.Count && track[i].T <= hit.T; i++)
            if (track[i].Hp > track[i - 1].Hp) since = track[i].T;
        return hit.T - since > 4 ? hit.T - since : null;
    }

    // The game reports the death a while after HP ran out; the action applied at that moment is the one that killed.
    internal static (Hit? Hit, DotTick? Tick) Fatal(Pull pull, Death death)
    {
        double? empty = null;
        uint seq = 0;
        if (pull.Health.TryGetValue(death.Victim, out var track))
            for (var i = track.Count - 1; i >= 0; i--)
            {
                if (track[i].T > death.T + 0.1) continue;
                if (track[i].Hp > 0) break;
                (empty, seq) = (track[i].T, track[i].Seq);
            }
        if (empty == null || empty < death.T - 8) empty = death.T;
        var hits = pull.Hits.Where(h => h.Target == death.Victim && h.Damage > 0 && h.Kind != HitKind.Heal && h.HpBefore > 0 && h.T <= empty + 0.05 && h.T > empty - 2.5).ToList();
        if (seq != 0 && hits.LastOrDefault(h => h.Seq == seq) is { } applied) return (applied, null);
        if (pull.Ticks.LastOrDefault(t => t.Target == death.Victim && t.T <= empty + 0.1 && t.T > empty - 1 && t.Damage >= t.HpBefore) is { } tick) return (null, tick);
        if (death.Killer is 0 or 0xE0000000 && !hits.Any(h => h.Damage >= h.HpBefore)) return (null, null);
        return (hits.LastOrDefault(h => h.Damage >= h.HpBefore) ?? hits.LastOrDefault(), null);
    }

    internal static string Attack(Pull pull, Hit hit)
    {
        if (hit.Name != "" && !hit.Name.StartsWith("unknown_", StringComparison.Ordinal)) return hit.Name;
        // Auto-attacks have no name; nothing else unnamed keeps hitting single targets all pull long.
        return pull.Hits.Count(h => h.Action == hit.Action && h.TargetCount == 1) >= 5 ? $"an auto-attack from {hit.SourceName}" : $"an unnamed attack from {hit.SourceName}";
    }

    private static string Names(Pull pull, IEnumerable<Hit> hits)
    {
        var names = hits.Select(h => pull.NameOf(h.Target)).Distinct().ToList();
        return names.Count > 3 ? $"{names.Count} others" : names.Count == 1 ? names[0] : string.Join(", ", names[..^1]) + " and " + names[^1];
    }

    private static string Percent(int hp, int max) => max <= 0 ? "?" : $"{Math.Max(1, 100L * hp / max)}%";
    private static string Seconds(double s) => $"{Math.Max(1, Math.Round(s)):F0} s";
}
