using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Turn of the Heavens: two lines, a knockback to one side and exploding rings, then a stack of four
// on each of two tethered players.
public sealed class FruBoundOfFaithCheck : IMechanicCheck
{
    private const string Mechanic = "Turn of the Heavens";
    private const uint FireLine = 40161, Blastburn = 40162, LightningLine = 40163, Burnout = 40164, SmallRing = 40152, LargeRing = 40153, Stack = 40167;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.HitsOf(LightningLine).FirstOrDefault() is not { } start || !P1Log.StillOpen(pull, start.T)) yield break;
        foreach (var (action, where, rule) in new[]
                 {
                     (LightningLine, "Burnt Strike", "The line itself kills; step out of it, and further out when it is lightning."),
                     (FireLine, "Burnt Strike", "The line itself kills. Stay just beside it until it has gone off."),
                     (Burnout, "Burnout", "A lightning line hits a second time and twice as wide."),
                     (SmallRing, "an exploding ring", "The rings on one side explode wide and on the other narrow; only the narrow side has room."),
                     (LargeRing, "an exploding ring", "The rings on one side explode wide and on the other narrow; only the narrow side has room."),
                 })
            if (FruLog.Struck(pull, pull.HitsOf(action, start.T - 1, start.T + 15), Mechanic, where, rule) is { } struck) yield return struck;
        if (pull.HitsOf(Blastburn).FirstOrDefault() is { } push
            && FruLog.KnockedOff(pull, push, Mechanic, "Blastburn pushes everyone 15y away from the line. Stand right next to it, on the side that is safe afterwards.") is { } off) yield return off;
        var stacks = FruLog.Resolves(pull, start.T, start.T + 20, Stack).Where(s => s.Count > 0).ToList();
        if (stacks.Count == 2 && FruLog.Counts(pull, stacks[0][0].T)
            && FruLog.Uneven(pull, stacks, 4, "Bound of Faith", "Four players share each tethered player's hit. If both tethers are in one group, someone has to swap.") is { } uneven) yield return uneven;
    }
}
