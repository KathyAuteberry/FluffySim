using System;
using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

// Bowels of Agony through Limit Cut, up to Black Hole. Works backwards: every finding starts from a
// death, so a passage everyone survived says nothing, however sloppy it was.
public sealed class PhaseThreeOpeningCheck : IMechanicCheck
{
    // By then the pull is lost and people die to whatever comes next.
    private const int Lost = 4;
    private const double SameBlow = 1.2;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        // Not always Bowels: a log can start in the middle of the phase.
        if (pull.Hits.FirstOrDefault(h => Opening.Contains(h.Action)) is not { } first) return [];
        var end = pull.Casts.FirstOrDefault(c => c.Action == BlackHole && c.T > first.T)?.T ?? double.MaxValue;
        var losses = pull.Deaths.Where(d => pull.Get(d.Victim) != null).Select(d => Loss.Of(pull, d)).Where(l => l.T >= first.T - 0.5 && l.T < end).OrderBy(l => l.T).ToList();

        var causes = new List<Cause>();
        foreach (var group in Group(losses))
        {
            var before = group[0].T - SameBlow;
            if (losses.Where(l => l.T < before && pull.IsDead(l.Who.Id, group[0].T)).Select(l => l.Who.Id).Distinct().Count() >= Lost) break;
            if (Explain(ctx, losses, group) is { } cause) causes.Add(cause);
        }
        return Link(causes);
    }

    private static readonly HashSet<uint> Opening = [ActionId.BowelsOfAgony, ActionId.StrayFlames, ActionId.StraySpray, ActionId.Inferno, ActionId.Tsunami, ActionId.Shockwave, Scenarios.Umad.UmadConstants.ActionId.UmbraSmash, Scenarios.Umad.UmadConstants.ActionId.VacuumWave];
    private const uint BlackHole = Scenarios.Umad.UmadConstants.ActionId.BlackHole;

    private static IEnumerable<List<Loss>> Group(List<Loss> losses)
    {
        var groups = new List<List<Loss>>();
        foreach (var loss in losses)
        {
            var reach = loss.Kind == LossKind.Charge ? 2 : SameBlow;
            if (groups.LastOrDefault(g => g[0].Kind == loss.Kind && loss.T - g[^1].T <= reach) is { } open && loss.Kind != LossKind.Auto) open.Add(loss);
            else groups.Add([loss]);
        }
        return groups.OrderBy(g => g[0].T);
    }

    private static Cause? Explain(PullContext ctx, List<Loss> losses, List<Loss> group)
    {
        var pull = ctx.Pull;
        return group[0].Kind switch
        {
            LossKind.Element => ElementLosses.Explain(ctx, losses, group),
            LossKind.Shockwave => ElementLosses.Shockwave(group),
            LossKind.Cyclone => ElementLosses.Cyclone(pull, losses, group),
            LossKind.Umbra => LimitCutLosses.Umbra(pull, group),
            LossKind.Gusts => LimitCutLosses.Gusts(pull, group),
            LossKind.Fall => LimitCutLosses.Fall(ctx, losses, group),
            LossKind.Charge => LimitCutLosses.Charge(pull, losses, group),
            LossKind.Buster => TankLosses.Buster(pull, group),
            LossKind.Auto or LossKind.Bowels => TankLosses.Worn(pull, group),
            _ => null,
        };
    }

    // A death explained by an earlier one points back at it, so the first mistake gets the blame.
    private static List<Finding> Link(List<Cause> causes)
    {
        string Key(int i) => FormattableString.Invariant($"p3-opening-{i}");
        return causes.Select((c, i) => c.Finding with
        {
            Key = Key(i),
            Victims = c.Losses.Select(l => l.Who.Id).Distinct().ToList(),
            Until = c.Losses[^1].Death.T + 0.5,
            LeadsTo = Enumerable.Range(i + 1, causes.Count - i - 1).Where(j => causes[j].Because.Any(b => c.Losses.Contains(b))).Select(Key).ToList(),
        }).ToList();
    }
}
