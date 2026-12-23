using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Three of eight images fire a line through the arena, which leaves one lane; there the party
// takes either two stacks or a circle each.
public sealed class FruUtopianSkyCheck : IMechanicCheck
{
    private const string Mechanic = "Utopian Sky";
    private const uint BlastingZone = 40157, Stack = 40159, Spread = 40160;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.HitsOf(BlastingZone).FirstOrDefault() is not { } first || !P1Log.StillOpen(pull, first.T)) yield break;
        if (FruLog.Struck(pull, pull.HitsOf(BlastingZone), Mechanic, "Blasting Zone", "Three images raise their swords and fire straight across the arena. Only the lane none of them points down is safe.") is { } struck)
        {
            yield return struck;
            yield break;
        }
        if (!FruLog.Counts(pull, first.T + 0.7)) yield break;
        if (FruLog.Overlap(pull, FruLog.Resolves(pull, first.T, first.T + 3, Spread), Mechanic, "With lightning everyone takes their own circle, four on each side of the safe lane.") is { } spread) yield return spread;
        if (FruLog.Uneven(pull, FruLog.Resolves(pull, first.T, first.T + 3, Stack).Where(s => s.Count > 0).ToList(), 4, Mechanic, "With fire there are two stacks of four, one at each end of the safe lane.") is { } uneven) yield return uneven;
    }
}
