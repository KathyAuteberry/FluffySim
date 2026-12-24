using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Kicks that are only safe right beside the boss or a mirror, each with a cone at its four closest
// players: first the boss and the blue mirror, then the two red mirrors.
public sealed class FruMirrorCheck : IMechanicCheck
{
    private const string Mechanic = "Mirror, Mirror";
    private const uint Mirror = 40179, Kick = 40203, Blue = 40204, Red = 40205, Cone = 40206;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.Casts.FirstOrDefault(c => c.Action == Mirror) is not { } start || !P1Log.StillOpen(pull, start.T)) yield break;
        foreach (var (actions, where) in new[] { (new[] { Kick, Blue }, "the first kick"), ([Red], "a red mirror's kick") })
            if (FruLog.Struck(pull, pull.Hits.Where(h => actions.Contains(h.Action) && h.T > start.T && h.T < start.T + 35), Mechanic, where,
                    "The kick is only safe right beside the boss or the mirror, within 4y, and the cone after it is on top of that.") is { } struck) yield return struck;
        foreach (var cones in FruLog.Waves(pull, 1, start.T, start.T + 35, Cone))
            if (FruLog.Counts(pull, cones[0][0].T)
                && FruLog.Crossed(pull, cones, Mechanic, "The boss and each mirror aim a cone at their four closest players. Spread out around it, and don't stand between it and the other group.") is { } crossed) yield return crossed;
    }
}
