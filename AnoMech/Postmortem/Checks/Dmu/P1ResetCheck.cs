using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// A party that jumps off together is restarting, and that is nobody's mistake. A lone jump isn't
// reported either: it is how players get rid of Damage Down.
public sealed class P1ResetCheck : IMechanicCheck
{
    private const int Together = 4;
    private const double Within = 15, Follows = 6, KnockbackTime = 3, RecentDamageDown = 30;
    // Hits that don't move anyone.
    private static readonly uint[] Harmless = [ActionId.AutoAttack, ActionId.LightOfJudgment];

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse) yield break;
        var falls = pull.Deaths.Where(d => P1Log.Fell(d) && d.T >= collapse.T - 0.05 && pull.Get(d.Victim) != null)
            .Select(d => (Death: d, Left: P1Log.LeftPlatform(pull, d))).OrderBy(f => f.Left).ToList();
        if (falls.Count == 0 || !P1Log.StillOpen(pull, falls[0].Death.T)) yield break;

        var group = falls.TakeWhile(f => f.Death.T < falls[0].Death.T + Within).ToList();
        if (group.Count < Together || group[1].Left > group[0].Left + Follows) yield break;
        // Somebody dying to a hit first is what they are restarting over.
        if (pull.Hits.Any(h => h.T >= collapse.T - 5 && h.T < group[1].Left && Pull.IsPlayer(h.Target) && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h))) yield break;
        var thrown = group.SelectMany(f => pull.Hits.Where(h => h.Target == f.Death.Victim && !Pull.IsPlayer(h.Source) && h.T > f.Left - KnockbackTime && h.T <= f.Left && !Harmless.Contains(h.Action))
            .Select(h => h.Action).Distinct()).GroupBy(a => a).Any(g => g.Count() * 2 >= group.Count);
        if (!thrown) yield return Reset(pull, group.Select(f => f.Death).ToList(), group[0].Left);
    }

    private static Finding Reset(Pull pull, List<Death> jumps, double left)
    {
        var marked = pull.Statuses.Where(s => s.Status == P1Log.DamageDown && s.Gained < left && s.Gained > left - RecentDamageDown).OrderBy(s => s.Gained).ToList();
        var detail = "Everyone was still up when the first one jumped.";
        if (marked.Count > 0) detail = $"Just before, {P1Log.Names(pull, marked.Select(s => s.Target))} had picked up Damage Down.";
        return new(left, "Reset", "The party jumped off the platform together to restart")
        {
            Detail = detail,
            Victims = jumps.Select(d => d.Victim).ToList(),
            Confidence = Confidence.Certain,
            Impact = Impact.Wipes,
            Until = jumps[^1].T + 0.1,
            Key = Judge.ResetKey,
        };
    }
}
