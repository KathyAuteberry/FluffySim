using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Turn of the Heavens: two lines, a knockback to one side and exploding rings, then a stack of four
// on each of two tethered players.
public sealed class FruBoundOfFaithCheck : IMechanicCheck
{
    private const string Mechanic = "Turn of the Heavens";
    private const uint FireLine = 40161, Blastburn = 40162, LightningLine = 40163, Burnout = 40164, SmallRing = 40152, LargeRing = 40153, Stack = 40167, Tethered = 40166;
    private const float Together = 3;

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
            && Swapped(ctx, stacks) is { } wrong) yield return wrong;
        else if (stacks.Count == 2 && FruLog.Counts(pull, stacks[0][0].T)
            && FruLog.Uneven(pull, stacks, 4, "Bound of Faith", "Four players share each tethered player's hit. If both tethers are in one group, someone has to swap.") is { } uneven)
            yield return uneven.AtFault.Count > 0 ? uneven : uneven with { Detail = $"{uneven.Detail} Nobody is named, because the party's spots don't show who belonged elsewhere." };
    }

    // Tanks' and healers' spots are one group and the four between them the other.
    private static Finding? Swapped(PullContext ctx, List<List<Hit>> stacks)
    {
        var pull = ctx.Pull;
        var t = stacks[0][0].T;
        if (stacks.All(s => s.Count == 4) && !stacks[0].Any(h => stacks[1].Any(o => o.Target == h.Target)) || FruLog.KnownSpots(ctx) is not { } spots) return null;
        var tethered = pull.HitsOf(Tethered, t - 4, t).Select(h => spots.FirstOrDefault(s => s.Value.Id == h.Target, new(-1, null!)).Key).Distinct().ToList();
        if (tethered.Count != 2 || tethered.Contains(-1)) return null;
        int[] cardinals = [0, 2, 4, 6];
        int[] Swap(int cardinal, int between) => [.. cardinals.Where(c => c != cardinal), between];
        var ids = stacks.Select(s => s.Select(h => h.Target).ToHashSet()).ToList();
        List<Member> Off(int[] group) => new[] { 0, 1 }.Select(a => spots.Where(s => !ids[group.Contains(s.Key) ? a : 1 - a].Contains(s.Value.Id)).Select(s => s.Value).ToList()).MinBy(o => o.Count)!;
        var (group, other) = (cardinals, cardinals);
        (int Goes, int Comes)? swap = null;
        if (tethered.All(s => s % 2 == 0))
        {
            // The tanks go before the healers, and Mana's second tank is in the south.
            var goes = (ctx.Mana ? new[] { 0, 4, 2 } : [0, 2, 6]).First(tethered.Contains);
            (swap, group, other) = ((goes, 5), Swap(goes, 5), Swap(tethered.First(s => s != goes), 5));
        }
        else if (tethered.All(s => s % 2 == 1))
        {
            var goes = new[] { 5, 3, 7 }.First(tethered.Contains);
            (swap, group, other) = ((goes, 0), Swap(0, goes), Swap(0, tethered.First(s => s != goes)));
        }
        var off = Off(group);
        // Some parties let the other tethered player go, and a few split into north and west against south and
        // east. When that fits what they did better, this order says nothing about them.
        if (Off(other).Count < off.Count || Off([0, 5, 6, 7]).Count < off.Count) return null;
        // The one who had to go can still be caught by both stacks without having left.
        if (swap is { } pair && !off.Contains(spots[pair.Goes]) && !off.Contains(spots[pair.Comes])
            && P1Log.At(pull, spots[pair.Goes].Id, t) is { } stayed && P1Log.At(pull, spots[pair.Comes].Id, t) is { } came && Vector2.Distance(stayed, came) < Together) off.Add(spots[pair.Goes]);
        const string rule = "Four players share each tethered player's hit. If both tethers are in one group, someone has to swap.";
        var hits = stacks.SelectMany(s => s).ToList();
        if (off.Count is 1 or 2)
            return FruLog.Report(pull, t, "Bound of Faith", $"{P1Log.Names(off)} {P1Log.Were(off)} in the wrong stack", rule, hits, off, Confidence.Likely, failed: true);
        return off.Count == 0 && Between(pull, spots, group, tethered, t) is { } between
            ? FruLog.Report(pull, t, "Bound of Faith", $"{between.Name} had a tether and stood too close to the other stack, so {hits.GroupBy(h => h.Target).Count(g => g.Count() > 1)} players were hit by both", rule, hits, [between], Confidence.Likely, failed: true)
            : null;
    }

    // Of the two tethered players, the one standing away from their own group.
    private static Member? Between(Pull pull, Dictionary<int, Member> spots, int[] group, List<int> tethered, double t)
    {
        float Away(int spot) => P1Log.At(pull, spots[spot].Id, t) is not { } at ? 0
            : spots.Where(s => s.Key != spot && group.Contains(s.Key) == group.Contains(spot)).Select(s => P1Log.At(pull, s.Value.Id, t) is { } other ? Vector2.Distance(at, other) : 99).Min();
        var (one, two) = (Away(tethered[0]), Away(tethered[1]));
        return one > Together && two < one / 2 ? spots[tethered[0]] : two > Together && one < two / 2 ? spots[tethered[1]] : null;
    }
}
