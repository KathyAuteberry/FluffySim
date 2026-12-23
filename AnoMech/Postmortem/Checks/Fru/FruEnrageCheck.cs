using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A phase that wasn't beaten in time. What the log can show is how much was left, and what deaths and
// Damage Down or Mark of Mortality had cost.
public sealed class FruEnrageCheck : IMechanicCheck
{
    private const double DeathDelay = 8, Early = 9;
    private const double Clear = 1.25;
    private const uint IceVeil = 40259;
    private const int BossHealth = 1_000_000;
    // These phases are over once the boss is down to 20%.
    private static readonly uint[] EndsAtAFifth = [40224, 40300];

    // Each one's cast is seen in every pull that gets there, and some even log its hit; it only kills when
    // the phase isn't over yet.
    private static readonly Dictionary<uint, (string Name, uint Hit, string Phase, double Length)> Enrages = new()
    {
        [40128] = ("Burnished Glory", 40128, "the Fatebreaker was", 165),
        [40224] = ("Absolute Zero", 40334, "the Usurper of Frost was", 180),
        [IceVeil] = ("Endless Ice Age", 40259, "the Ice Veil was", 50),
        [40300] = ("Memory's End", 40336, "the Oracle of Darkness was", 160),
        [40245] = ("Absolute Zero", 40245, "the Usurper of Frost and the Oracle of Darkness were", 170),
        [40328] = ("Paradise Lost", 40328, "Pandora was", 280),
    };

    internal static bool IsEnrage(uint cast) => Enrages.ContainsKey(cast);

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
            // It can still be beaten while the cast runs, but whoever jumps off by then has given up.
            var last = Math.Min(landing - 0.5, DeathCause.GaveUpAt(pull) is { } off && off > cast.T ? off - 1 : double.MaxValue);
            var costs = pull.Party.Select(m => Cost(pull, m, from, last)).Where(c => c.Down || c.Marked != null).OrderByDescending(c => c.Damage).ToList();
            // The fewest whose lost damage would have been enough.
            var enough = left is > 0 ? Enumerable.Range(1, Math.Min(3, costs.Count)).Select(n => costs.Take(n).ToList()).FirstOrDefault(c => c.Sum(x => x.Damage) >= left) : null;
            var end = landed ? "went off" : "was about to go off";
            yield return new(cast.T, "Enrage", enough == null
                ? $"The party ran out of time: {boss} still up when {name} {end}"
                : $"{Blame(pull, enough)}, and the damage that cost let {boss[..boss.LastIndexOf(' ')]} reach {name}")
            {
                Detail = string.Join(" ", new[]
                {
                    left is > 0 ? $"{(left < 50_000 ? "Less than 0.1M" : Millions(left.Value))} more damage was needed." : "",
                    costs.Count == 0 ? "Nobody had died or picked up Damage Down in this phase, so it was damage alone. Nobody is named, because the whole party's damage is behind that."
                        : left is > 0 && enough == null ? $"Deaths{(costs.Any(c => c.Marked?.Status == FruLog.MarkOfMortality) ? ", Mark of Mortality" : "")} and Damage Down in this phase cost about {Millions(costs.Sum(c => c.Damage))}, so that alone doesn't explain it."
                        : left is not > 0 ? $"{P1Log.Names(costs.Select(c => c.Who).ToList())} had died or had Damage Down in this phase." : "",
                    Shorted(pull, enough ?? []),
                }.Where(x => x != "")),
                AtFault = enough?.Where(c => c.Marked != null).SelectMany(c => FruLog.Earned(pull, c.Marked!)).Distinct().ToList() ?? [],
                Victims = pull.Deaths.Where(d => d.T >= cast.T && d.T < landing + DeathDelay).Select(d => d.Victim).Distinct().ToList(),
                // Some of what is lost in the crystal phase would have gone into the crystals and not the veil.
                Confidence = enough == null || cast.Action != IceVeil && enough.Sum(c => c.Damage) >= left * Clear ? Confidence.Certain : Confidence.Likely, Impact = Impact.Wipes, Until = landing + DeathDelay,
                Evidence = costs.Where(c => c.Damage >= 50_000).Take(4).Select(c => new Evidence(c.Marked?.Gained ?? pull.Deaths.First(d => d.Victim == c.Who.Id && d.T > from).T, $"{c.Who.Name} lost about {Millions(c.Damage)} damage to {(c.Down ? c.Marked != null ? $"being down and {Mark([c])}" : "being down" : Mark([c]))}.")).OrderBy(e => e.T).ToList(),
            };
        }
    }

    private static string Blame(Pull pull, List<Loss> losses)
    {
        var died = losses.Where(c => c.MostlyDown).Select(c => c.Who).ToList();
        var (mortal, own) = (new List<Loss>(), new List<Loss>());
        foreach (var loss in losses.Where(c => !c.MostlyDown)) (loss.Marked!.Status == FruLog.MarkOfMortality ? mortal : own).Add(loss);
        var caused = mortal.SelectMany(c => FruLog.Earned(pull, c.Marked!)).Distinct().ToList();
        return string.Join(", ", new[]
        {
            died.Count > 0 ? $"the party lost {P1Log.Names(died)} in this phase" : "",
            own.Count > 0 ? $"{P1Log.Names(own.Select(c => c.Who).ToList())} had Damage Down" : "",
            mortal.Count == 0 ? "" : $"a stack that was a player short{(caused.Count > 0 ? $" because of {P1Log.Names(caused)}" : "")} left Mark of Mortality on {P1Log.Names(mortal.Select(c => c.Who).ToList())}",
        }.Where(x => x != "")) is var all ? char.ToUpperInvariant(all[0]) + all[1..] : "";
    }

    // Mark of Mortality isn't the doing of the players who have it.
    private static string Shorted(Pull pull, List<Loss> losses)
    {
        if (!losses.Any(c => c.Marked?.Status == FruLog.MarkOfMortality)) return "";
        var caused = losses.Where(c => c.Marked?.Status == FruLog.MarkOfMortality).SelectMany(c => FruLog.Earned(pull, c.Marked!)).Distinct().ToList();
        return $"Mark of Mortality comes from a stack that is a player short{(caused.Count > 0 ? "." : ". The log doesn't show whose mistake that was.")}";
    }

    private static string Mark(IEnumerable<Loss> losses)
        => string.Join(" or ", losses.Select(c => c.Marked!.Status == FruLog.MarkOfMortality ? "Mark of Mortality" : "Damage Down").Distinct());

    private sealed record Loss(Member Who, bool Down, bool MostlyDown, StatusSpan? Marked, double Damage);

    // What being down cost at the rate the player managed while up, and what Damage Down and Mark of Mortality took off their hits.
    // Weakness is left out.
    private static Loss Cost(Pull pull, Member who, double from, double to)
    {
        var down = pull.Deaths.Any(d => d.Victim == who.Id && d.T > from && d.T < to) ? Enumerable.Range(0, (int)(to - from)).Count(s => pull.IsDead(who.Id, from + s)) : 0;
        var marks = pull.Statuses.Where(s => FruLog.Weakens(s) && s.Target == who.Id && s.Gained > from && s.Gained < to).ToList();
        var (clean, marked) = (0.0, 0.0);
        foreach (var hit in pull.Hits.Where(h => h.Source == who.Id && !FruLog.LimitBreaks.Contains(h.Action) && pull.IsEnemy(h.Target) && h.T >= from && h.T < to))
            // Each mark leaves a tenth, so nine times what still got through was lost to one and 99 times to two.
            if (marks.Where(s => s.ActiveAt(hit.T)).DistinctBy(s => s.Status).Count() is > 0 and var on) marked += hit.Damage * (Math.Pow(10, on) - 1); else clean += hit.Damage;
        var up = to - from - down - marks.Sum(s => Math.Min(s.Lost ?? to, to) - s.Gained);
        var missed = up > 0 ? clean / up * down : 0;
        return new(who, down > 0, down > 0 && (marks.Count == 0 || missed >= marked), marks.Count > 0 ? marks[0] : null, missed + marked);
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
