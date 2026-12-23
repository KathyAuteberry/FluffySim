using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

public sealed class TeleTrouncingCheck : IMechanicCheck
{
    private const string Mechanic = "Tele-trouncing";
    private const uint Sleep = 0x131E;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx) => SleptWhileConfused(ctx.Pull);

    // Sleep is aimed at four players and hits everyone near them. A confused player it reaches falls
    // asleep instead of walking, so their arrows never get ridden.
    private static IEnumerable<Finding> SleptWhileConfused(Pull pull)
    {
        foreach (var asleep in pull.Statuses.Where(s => s.Status == Sleep))
        {
            if (!pull.StatusesOf(asleep.Target, StatusId.Confused).Any(c => c.Gained > asleep.Gained - 2 && c.Gained < asleep.Gained + 2)) continue;
            var resolve = pull.Resolves(ActionId.IdyllicWill, asleep.Gained - 2, asleep.Gained).FirstOrDefault(g => g.Count() > 1 && g.Any(h => h.Target == asleep.Target));
            if (resolve == null || pull.Get(asleep.Target) is not { } victim) continue;
            var hit = resolve.First(h => h.Target == asleep.Target);
            if (resolve.Where(h => h.Target != asleep.Target).MinBy(h => h.TargetIndex) is not { } aimed || pull.Get(aimed.Target) is not { } sleeper) continue;
            var gap = pull.At(victim.Id, hit.T) is { } a && pull.At(sleeper.Id, hit.T) is { } b ? Vector2.Distance(a.At, b.At) : (float?)null;
            yield return new(hit.T, Mechanic, $"{victim.Name} and {sleeper.Name} stood too close, so the sleep meant for {sleeper.Name} also hit {victim.Name}")
            {
                Detail = $"{victim.Name} was confused and should have walked through the arrows, but slept instead and never moved.",
                AtFault = [victim, sleeper],
                Victims = pull.Party.Select(m => m.Id).ToList(),
                Confidence = Confidence.Certain,
                Impact = Impact.Wipes,
                Until = hit.T + 30,
                Evidence =
                [
                    new(hit.T, $"One Idyllic Will hit both players{(gap is { } g ? System.FormattableString.Invariant($", {g:F1}y apart") : "")}."),
                    new(asleep.Gained, $"{victim.Name} got Sleep on top of Confused."),
                ],
            };
        }
    }
}
