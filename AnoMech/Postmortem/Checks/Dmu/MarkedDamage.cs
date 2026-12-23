using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Fru;

namespace AnoMech.Postmortem.Checks.Dmu;

// What Damage Down cost the party in a stretch of the fight, to weigh against the HP an enraging boss had left.
internal static class MarkedDamage
{
    // Damage Down leaves a player a tenth of their damage here. Limit Breaks keep all of theirs.
    private const double Remains = 0.1;
    // How far past the missing damage the estimate has to be before nothing else can matter.
    private const double Clear = 1.25;

    public sealed record Loss(Member Who, StatusSpan Mark, double Damage);

    public static List<Loss> ToDamageDown(Pull pull, double from, double to)
        => pull.Statuses.Where(s => GivingUp.IsDamageDown(s) && s.Gained < to && (s.Lost ?? to) > from && pull.Get(s.Target) != null).GroupBy(s => s.Target)
            .Select(g => new Loss(pull.Get(g.Key)!, g.MinBy(s => s.Gained)!, (1 / Remains - 1) * pull.Hits
                .Where(h => h.Source == g.Key && !FruLog.LimitBreaks.Contains(h.Action) && pull.IsEnemy(h.Target) && h.Kind is HitKind.Damage or HitKind.Blocked or HitKind.Parried && h.T >= from && h.T < to && g.Any(s => s.ActiveAt(h.T))).Sum(h => (double)h.Damage)))
            .OrderByDescending(l => l.Damage).ToList();

    // Only when that damage alone would have brought the boss down in time.
    public static Finding? Decisive(Pull pull, double from, double enrage, double missing, string key)
    {
        if (missing <= 0) return null;
        var lost = ToDamageDown(pull, from, enrage);
        var alone = lost.Where(l => l.Damage >= missing).ToList();
        var who = alone.Count > 0 ? alone : lost.Sum(l => l.Damage) >= missing ? lost.Where(l => l.Damage >= missing * 0.25).ToList() : [];
        if (who.Count == 0) return null;
        var first = who.MinBy(l => l.Mark.Gained)!;
        var close = who.Sum(l => l.Damage) < missing * Clear;
        var down = close ? pull.Party.Where(m => who.All(l => l.Who != m) && Enumerable.Range(3, 27).Count(s => pull.IsDead(m.Id, enrage - s)) >= 3).ToList() : [];
        return new(first.Mark.Gained, GivingUp.SourceOf(pull, first.Mark) ?? "Damage Down", $"{P1Log.Names(who.Select(l => l.Who))} got Damage Down, and the damage that cost let Kefka reach his enrage")
        {
            Detail = $"It cost about {Millions(who.Sum(l => l.Damage))} damage, and only {Millions(missing)} was missing. Damage Down takes away 90% of a player's damage, so dying early to lose it costs less than waiting it out.{(down.Count > 0 ? $" It was close, and {P1Log.Names(down)} being dead near the end cost damage too." : "")}",
            AtFault = who.Where(l => !GivingUp.Shared(pull, l.Mark)).Select(l => l.Who).ToList(), Victims = pull.Party.Select(m => m.Id).ToList(),
            Confidence = close ? Confidence.Likely : Confidence.Certain, Impact = Impact.Wipes, Until = enrage + 15, LeadsTo = [key],
            Evidence = who.Select(l => new Evidence(l.Mark.Gained, FormattableString.Invariant($"{l.Who.Name} had Damage Down for {(l.Mark.Lost is { } gone && gone < enrage ? gone : enrage) - l.Mark.Gained:F0} s, worth about {l.Damage / 1e6:F1}M damage."))).ToList(),
        };
    }

    private static string Millions(double damage) => FormattableString.Invariant($"{damage / 1e6:F1}M");
}
