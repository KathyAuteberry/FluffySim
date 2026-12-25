using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem;

// Why a party jumped off together with nobody killed first. It hardly ever does so without a reason.
public static class GivingUp
{
    // Some parties play on for a while before they give up, so an older mark is still the likely reason.
    private const double Recent = 30, Earlier = 60, Opening = 60;
    // Casts are started so that they land as the countdown ends, never this much sooner.
    private const double EarlyPull = 2;

    public static Finding? Explain(Pull pull, double left, double until)
    {
        var everyone = pull.Party.Select(m => m.Id).ToList();
        List<StatusSpan> Marks(double within) => pull.Statuses.Where(s => IsDamageDown(s) && s.Gained < left && s.Gained > left - within && pull.Get(s.Target) != null).OrderBy(s => s.Gained).DistinctBy(s => s.Target).ToList();
        var recent = Marks(Recent);
        var marks = recent.Count > 0 ? recent : Marks(Earlier);
        if (marks.Count > 0)
        {
            var who = marks.Select(s => pull.Get(s.Target)!).ToList();
            var attacks = marks.Select(s => SourceOf(pull, s)).OfType<string>().Distinct().ToList();
            return new(marks[0].Gained, attacks.Count > 0 ? attacks[0] : "Damage Down", $"{Names(who)} got Damage Down{(attacks.Count > 0 ? $" from {string.Join(" and ", attacks)}" : "")}, so the party jumped off to restart")
            {
                Detail = pull.Territory == 1363 ? Shown(pull, marks) : "",
                AtFault = marks.Where(s => !Shared(pull, s)).Select(s => pull.Get(s.Target)!).ToList(), Victims = everyone, Confidence = recent.Count > 0 ? Confidence.Certain : Confidence.Likely, Impact = Impact.Wipes, Until = until, LeadsTo = [Judge.ResetKey],
                Evidence = marks.Select(s => new Evidence(s.Gained, $"{pull.NameOf(s.Target)} got Damage Down{(SourceOf(pull, s) is { } from ? $" from {from}" : "")}.")).ToList(),
            };
        }
        if (pull.CountdownLeft is not > EarlyPull || left > Opening) return null;
        var puller = pull.Puller is { } id ? pull.Get(id) : null;
        return new(0, "Early pull", FormattableString.Invariant($"{puller?.Name ?? "Someone"} pulled {pull.CountdownLeft:F1} s before the countdown ended, so the party jumped off to restart"))
        {
            AtFault = puller == null ? [] : [puller], Victims = everyone, Confidence = Confidence.Likely, Impact = Impact.Wipes, Until = until, LeadsTo = [Judge.ResetKey],
        };
    }

    private static string Shown(Pull pull, List<StatusSpan> marks)
    {
        var told = marks.Select(s => (s.Gained, Text: HitBehind(pull, s) is { } hit ? P1MysteryMagicCheck.Told(hit.Action) : null)).Where(x => x.Text != null).ToList();
        var texts = told.DistinctBy(x => x.Text).ToList();
        return string.Join(" ", texts.Select(x => texts.Count > 1 ? $"At {ReportText.Clock(x.Gained)}, {char.ToLowerInvariant(x.Text![0])}{x.Text[1..]}" : x.Text));
    }

    public static bool IsDamageDown(StatusSpan status) => status.Name is "Damage Down" or "ダメージ低下";

    // Three or more marked by one moment share somebody's failed mechanic, and the mark doesn't say whose.
    public static bool Shared(Pull pull, StatusSpan mark)
        => pull.Statuses.Where(s => IsDamageDown(s) && Math.Abs(s.Gained - mark.Gained) < 0.7 && pull.Get(s.Target) != null).Select(s => s.Target).Distinct().Count() >= 3;

    // The hit that gave a status, which lands up to a second or so before it shows.
    public static string? SourceOf(Pull pull, StatusSpan status) => HitBehind(pull, status)?.Name;

    private static Hit? HitBehind(Pull pull, StatusSpan status)
        => pull.Hits.Where(h => h.Target == status.Target && pull.IsEnemy(h.Source) && h.T <= status.Gained + 0.05 && h.T > status.Gained - 1.6 && h.Name != "" && !h.Name.StartsWith("unknown_", StringComparison.Ordinal))
            .OrderBy(h => !HitsUnmarked(pull, h, status)).ThenBy(h => h.Damage > 0).LastOrDefault();

    // Of two attacks at once, the one that spared everybody without a mark is what gave it.
    private static bool HitsUnmarked(Pull pull, Hit hit, StatusSpan status)
        => pull.Hits.Any(h => h.Action == hit.Action && Math.Abs(h.T - hit.T) < 0.3 && pull.Get(h.Target) != null
            && !pull.Statuses.Any(s => IsDamageDown(s) && s.Target == h.Target && Math.Abs(s.Gained - status.Gained) < 0.7));

    private static string Names(IReadOnlyList<Member> members)
        => members.Count == 1 ? members[0].Name : $"{string.Join(", ", members.Take(members.Count - 1).Select(m => m.Name))} and {members[^1].Name}";
}
