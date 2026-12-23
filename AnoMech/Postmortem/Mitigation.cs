using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem;

// What stood between a player and a hit: on them, on the attacker, and what had only just run out.
public static class Mitigation
{
    private const double JustBefore = 3, Lately = 12;

    // How much of any damage each takes off, in percent. Zero where that depends on the kind of damage
    // or on what else is up, and for shields and invulnerabilities.
    private static readonly Dictionary<uint, int> OnPlayer = new()
    {
        [0x4A7] = 20, [0x4A] = 30, [0x59] = 30, [0x2EB] = 30, [0x72A] = 30, [0xEF5] = 40, [0xEF8] = 40, [0xEFB] = 40, [0xEFE] = 40,
        [0xA72] = 15, [0xA73] = 15, [0x497] = 15, [0xA76] = 10, [0xA77] = 10, [0x742] = 10, [0xA7A] = 10, [0xA7B] = 15, [0xA7C] = 15, [0x728] = 10,
        [0x12B] = 10, [0x751] = 10, [0xA94] = 15, [0xA9D] = 10, [0xA97] = 10, [0x351] = 10, [0xF38] = 10, [0xA3A] = 10, [0xA3B] = 10, [0xBBB] = 10,
        [0x78E] = 15, [0x79F] = 15, [0x722] = 15,
        [0x496] = 0, [0x2EA] = 0, [0x766] = 0, [0x72F] = 0, [0x13D] = 0, [0xA93] = 0, [0x4D] = 0, [0x57] = 0, [0xF0E] = 0, [0x4D0] = 0,
        [0x129] = 0, [0x77E] = 0, [0xA2F] = 0, [0xA31] = 0, [0xA34] = 0, [0xA35] = 0, [0xD25] = 0, [0x4C2] = 0, [0xF3F] = 0, [0x77D] = 0, [0x761] = 0, [0x781] = 0,
        [0x49A] = 0, [0x552] = 0, [0x5B1] = 0, [0xEF6] = 0, [0xA8E] = 0, [0x1E8] = 0, [0xA8] = 0, [0xE66] = 0,
        [0x52] = 0, [0x199] = 0, [0x32A] = 0, [0x32B] = 0, [0xCB7] = 0, [0x72C] = 0,
    };

    private static readonly Dictionary<uint, int> OnEnemy = new() { [0x4A9] = 10, [0x35C] = 10, [0x4AB] = 0, [0x4B3] = 0 };

    public static bool Protects(uint status) => OnPlayer.ContainsKey(status);

    public static IReadOnlyList<string> On(Pull pull, uint member, double t)
        => pull.Statuses.Where(s => s.Target == member && OnPlayer.ContainsKey(s.Status) && s.ActiveAt(t)).Select(s => s.Name).Distinct().ToList();

    // An attack often comes from an invisible helper of the same name, while the debuffs sit on the boss.
    public static IReadOnlyList<string> OnAttacker(Pull pull, Hit hit)
        => pull.Statuses.Where(s => OnEnemy.ContainsKey(s.Status) && s.ActiveAt(hit.T) && FromAttacker(pull, hit, s)).Select(s => s.Name).Distinct().ToList();

    // Each with the seconds between its end and the hit.
    public static IReadOnlyList<(string Name, double Early, int Percent)> JustEnded(Pull pull, Hit hit)
        => pull.Statuses.Where(s => s.Lost is { } lost && lost <= hit.T && lost > hit.T - JustBefore && s.Duration > 0 && lost >= s.Gained + s.Duration - 0.5
                                    && (s.Target == hit.Target ? OnPlayer.ContainsKey(s.Status) : OnEnemy.ContainsKey(s.Status) && FromAttacker(pull, hit, s))
                                    && !pull.Statuses.Any(o => o.Target == s.Target && o.Status == s.Status && o.ActiveAt(hit.T)))
            .Select(s => (s.Name, hit.T - s.Lost!.Value, OnPlayer.TryGetValue(s.Status, out var p) ? p : OnEnemy[s.Status])).DistinctBy(s => s.Name).OrderBy(s => s.Item2).ToList();

    // The one that ran out just before a hit it alone would have made survivable.
    public static (string Name, double Early, int Percent)? Missed(Pull pull, Hit hit)
        => JustEnded(pull, hit).Where(e => e.Percent > 0 && hit.Damage >= hit.HpBefore && hit.Damage * (1 - e.Percent / 100.0) < hit.HpBefore).Select(e => ((string, double, int)?)e).FirstOrDefault();

    // Shields left just before the hit, in HP. Damage in the log is what got past them.
    public static int Shield(Pull pull, uint member, double t)
        => pull.Shields.TryGetValue(member, out var track) && track.LastOrDefault(s => s.T <= t) is { MaxHp: > 0 } last ? (int)(last.Percent / 100.0 * last.MaxHp) : 0;

    public static string Describe(Pull pull, Hit hit)
    {
        var up = On(pull, hit.Target, hit.T);
        var shield = Shield(pull, hit.Target, hit.T);
        var debuffs = OnAttacker(pull, hit);
        var ended = JustEnded(pull, hit);
        return $"{(up.Count == 0 ? "No mitigation was up." : $"Up: {string.Join(", ", up)}.")}{(shield > 0 ? $" Shield: {ReportText.Number(shield)}." : " No shield left.")}"
               + (debuffs.Count == 0 ? "" : $" On {hit.SourceName}: {string.Join(", ", debuffs)}.")
               + (ended.Count == 0 ? "" : $" Ran out just before: {string.Join(", ", ended.Select(e => FormattableString.Invariant($"{e.Name} ({Math.Max(0.1, e.Early):F1} s)")))}.");
    }

    // The two strong ones each tank has for themself, with the time until they are back. The weaker ones are
    // left out: tanks who live through a buster skip them just as often.
    private static readonly (uint Job, uint Status, string Name, int Recast)[] TankCooldowns =
        [(19, 0xEF5, "Guardian", 120), (21, 0xEF8, "Damnation", 120), (32, 0xEFB, "Shadowed Vigil", 120), (37, 0xEFE, "Great Nebula", 120), (0, 0x4A7, "Rampart", 90)];
    // What was pressed and over before the pull began is not in the log.
    private const double Known = 30, Ready = 3;

    // What a tank could have pressed for this hit and didn't. It may have been held back for a later one.
    public static IReadOnlyList<(string Name, int Percent)> Unused(Pull pull, Hit hit)
        => hit.T < Known || pull.Get(hit.Target) is not { IsTank: true } tank ? []
            : TankCooldowns.Where(c => (c.Job == 0 || c.Job == tank.Job) && !pull.Statuses.Any(s => s.Target == tank.Id && s.Source == tank.Id && s.Status == c.Status && s.Gained <= hit.T + 1.5 && s.Gained > hit.T - c.Recast - Ready))
                .Select(c => (c.Name, OnPlayer[c.Status])).ToList();

    // What was missing for a tankbuster, as far as one mitigation alone would have made the difference.
    // Before is what the hits just ahead of it, which the same button would have covered, had taken.
    public static string? Enough(Pull pull, Hit hit, int before = 0)
    {
        var name = pull.NameOf(hit.Target);
        if (Missed(pull, hit) is { } gone) return FormattableString.Invariant($"{gone.Name} ran out {Math.Max(0.1, gone.Early):F1} s before the hit; with it, {name} would have lived.");
        return Unused(pull, hit).Where(u => hit.Damage * (1 - u.Percent / 100.0) < hit.HpBefore + before * (u.Percent / 100.0)).Select(u => $"{u.Name} was ready and not used; with it, {name} would have lived.").FirstOrDefault();
    }

    public static string DescribeForTank(Pull pull, Hit hit)
        => $"{Describe(pull, hit)}{(Unused(pull, hit) is { Count: > 0 } left ? $" Ready but not used: {string.Join(", ", left.Select(u => u.Name))}." : "")}";

    // Which kind was missing for hits taken as intended: only healing helps somebody who is low, and only
    // shields and mitigation somebody who is full.
    public static string Gap(IReadOnlyCollection<(int Hp, int Damage, int Max)> hits)
        => hits.All(h => h.Hp >= h.Max * 0.97) ? "They were at full health, so a shield or mitigation was missing."
            : hits.All(h => h.Hp < h.Max * 0.8 && h.Damage < h.Max * 0.9) ? "At full health they would have lived, so healing was missing."
            : "It needed more healing, shields or mitigation.";

    // The same for real hits. One that ran out moments before says more than any of those.
    public static string Gap(Pull pull, IReadOnlyCollection<Hit> hits, Func<Hit, int> taken)
        => hits.Count == 1 && Missed(pull, hits.First()) is { } gone && taken(hits.First()) == hits.First().Damage
            ? FormattableString.Invariant($"{gone.Name} ran out {Math.Max(0.1, gone.Early):F1} s before the hit; with it, {pull.NameOf(hits.First().Target)} would have lived.")
            : Gap(hits.Select(h => (h.HpBefore, taken(h), h.MaxHp)).ToList());

    // What had already hurt a player in the seconds before a hit, the largest first.
    public static string Before(Pull pull, uint member, double t)
    {
        var taken = pull.Hits.Where(h => h.Target == member && pull.IsEnemy(h.Source) && h.Damage > 0 && h.T > t - Lately && h.T < t - 0.4 && h.Damage > h.MaxHp * 0.1)
            .OrderByDescending(h => h.Damage).Take(2).OrderBy(h => h.T).ToList();
        return taken.Count == 0 ? "" : $" Before that they had taken {string.Join(" and ", taken.Select(h => $"{h.Damage / 1000}k from {DeathCause.Attack(pull, h)} at {ReportText.Clock(h.T)}"))}.";
    }

    private static bool FromAttacker(Pull pull, Hit hit, StatusSpan s) => s.Target == hit.Source || (pull.IsEnemy(s.Target) && hit.SourceName != "" && pull.NameOf(s.Target) == hit.SourceName);
}
