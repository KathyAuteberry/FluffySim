using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A phase that wasn't beaten in time. What the log can show is how much was left, and what deaths and
// Damage Down had cost.
public sealed class FruEnrageCheck : IMechanicCheck
{
    private const double DeathDelay = 8, Early = 9;
    // Damage Down takes off nine tenths, so nine times what still got through was lost.
    private const double MarkedShare = 9, Clear = 1.25;
    private const int BossHealth = 1_000_000;
    // These phases are over once the boss is down to 20%.
    private static readonly uint[] EndsAtAFifth = [40224, 40300];

    // Each one's cast is seen in every pull that gets there, and some even log its hit; it only kills when
    // the phase isn't over yet.
    private static readonly Dictionary<uint, (string Name, uint Hit, string Phase, double Length)> Enrages = new()
    {
        [40128] = ("Burnished Glory", 40128, "the Fatebreaker was", 165),
        [40224] = ("Absolute Zero", 40334, "the Usurper of Frost was", 180),
        [40259] = ("Endless Ice Age", 40259, "the Ice Veil was", 50),
        [40300] = ("Memory's End", 40336, "the Oracle of Darkness was", 160),
        [40245] = ("Absolute Zero", 40245, "the Usurper of Frost and the Oracle of Darkness were", 170),
        [40328] = ("Paradise Lost", 40328, "Pandora was", 280),
    };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse || pull.Outcome != Outcome.Wipe) yield break;
        foreach (var cast in pull.Casts.Where(c => Enrages.ContainsKey(c.Action)))
        {
            var (name, hit, boss, length) = Enrages[cast.Action];
            var landing = cast.T + cast.Duration;
            var landed = pull.HitsOf(hit, cast.T, landing + 3).Any(h => Pull.IsPlayer(h.Target) && (P1Log.Killed(pull, h) || h.HpBefore > 0 && h.Damage >= h.HpBefore && pull.WipeAt < landing + DeathDelay));
            // Parties that see it coming jump off before it lands.
            if (!landed && !(DeathCause.GaveUpAt(pull) is { } gaveUp && collapse.T > gaveUp - 1 && gaveUp > landing - Early && gaveUp < landing + 1 && !pull.HitsOf(hit).Any())) continue;
            var from = landing - length;
            var left = Missing(pull, cast.Action, landing);
            if (!landed && left is <= 0) continue;
            var costs = pull.Party.Select(m => Cost(pull, m, from, cast.T)).Where(c => c.Down || c.Marked != null).OrderByDescending(c => c.Damage).ToList();
            // The fewest whose lost damage would have been enough.
            var enough = left is > 0 ? Enumerable.Range(1, Math.Min(3, costs.Count)).Select(n => costs.Take(n).ToList()).FirstOrDefault(c => c.Sum(x => x.Damage) >= left) : null;
            var end = landed ? "went off" : "was about to go off";
            yield return new(cast.T, "Enrage", enough == null
                ? $"The party ran out of time: {boss} still up when {name} {end}"
                : $"{Blame(enough)}, and the damage that cost let {boss[..boss.LastIndexOf(' ')]} reach {name}")
            {
                Detail = string.Join(" ", new[]
                {
                    left is > 0 ? $"{(left < 50_000 ? "Less than 0.1M" : Millions(left.Value))} more damage was needed." : "",
                    costs.Count == 0 ? "Nobody had died or picked up Damage Down in this phase, so it was damage alone."
                        : left is > 0 && enough == null ? $"Deaths and Damage Down in this phase cost about {Millions(costs.Sum(c => c.Damage))}, so that alone doesn't explain it."
                        : left is not > 0 ? $"{P1Log.Names(costs.Select(c => c.Who).ToList())} had died or had Damage Down in this phase." : "",
                }.Where(x => x != "")),
                AtFault = enough?.Where(c => c.Marked != null).Select(c => c.Who).ToList() ?? [],
                Victims = pull.Deaths.Where(d => d.T >= cast.T && d.T < landing + DeathDelay).Select(d => d.Victim).Distinct().ToList(),
                Confidence = enough == null || enough.Sum(c => c.Damage) >= left * Clear ? Confidence.Certain : Confidence.Likely, Impact = Impact.Wipes, Until = landing + DeathDelay,
                Evidence = costs.Where(c => c.Damage >= 50_000).Take(4).Select(c => new Evidence(c.Marked?.Gained ?? pull.Deaths.First(d => d.Victim == c.Who.Id && d.T > from).T, $"{c.Who.Name} lost about {Millions(c.Damage)} damage to {(c.Down ? c.Marked != null ? "being down and Damage Down" : "being down" : "Damage Down")}.")).OrderBy(e => e.T).ToList(),
            };
        }
    }

    private static string Blame(List<Loss> losses)
    {
        var died = losses.Where(c => c.Down).Select(c => c.Who).ToList();
        var marked = losses.Where(c => !c.Down).Select(c => c.Who).ToList();
        return string.Join(" and ", new[] { died.Count > 0 ? $"{P1Log.Names(died)} died in this phase" : "", marked.Count > 0 ? $"{P1Log.Names(marked)} had Damage Down" : "" }.Where(x => x != ""));
    }

    private sealed record Loss(Member Who, bool Down, StatusSpan? Marked, double Damage);

    // What being down cost at the rate the player managed while up, and what Damage Down took off their hits.
    // Weakness is left out.
    private static Loss Cost(Pull pull, Member who, double from, double to)
    {
        var down = pull.Deaths.Any(d => d.Victim == who.Id && d.T > from && d.T < to) ? Enumerable.Range(0, (int)(to - from)).Count(s => pull.IsDead(who.Id, from + s)) : 0;
        var marks = pull.Statuses.Where(s => s.Status == P1Log.DamageDown && s.Target == who.Id && s.Gained > from && s.Gained < to).ToList();
        var (clean, marked) = (0.0, 0.0);
        foreach (var hit in pull.Hits.Where(h => h.Source == who.Id && pull.IsEnemy(h.Target) && h.T >= from && h.T < to))
            if (marks.Any(s => s.ActiveAt(hit.T))) marked += hit.Damage; else clean += hit.Damage;
        var up = to - from - down - marks.Sum(s => Math.Min(s.Lost ?? to, to) - s.Gained);
        return new(who, down > 0, marks.Count > 0 ? marks[0] : null, (up > 0 ? clean / up * down : 0) + marked * MarkedShare);
    }

    // How much more damage would have ended the phase when the cast did.
    private static double? Missing(Pull pull, uint cast, double landing)
    {
        var last = pull.Hits.Where(h => pull.IsEnemy(h.Target) && h.MaxHp > BossHealth && h.T > landing - 20 && h.T < landing + 1)
            .GroupBy(h => h.Target).Select(g => g.Last()).ToList();
        return last.Count == 0 ? null : last.Sum(h => Math.Max(0, h.HpBefore - h.Damage - (EndsAtAFifth.Contains(cast) ? h.MaxHp * 0.2 : 0)));
    }

    private static string Millions(double damage) => FormattableString.Invariant($"{damage / 1e6:F1}M");
}
