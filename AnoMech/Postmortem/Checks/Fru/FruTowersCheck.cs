using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Three towers for the six who aren't tanks, with a line through the middle that either widens or
// pushes to the sides just before they go off.
public sealed class FruTowersCheck : IMechanicCheck
{
    private const string Mechanic = "P1 towers";
    private const uint Failed = 40132, FailedToo = 40136, FireLine = 40129, Blastburn = 40130, LightningLine = 40133, Burnout = 40134;
    private static readonly Dictionary<uint, int> Towers = new()
        { [40131] = 1, [40135] = 1, [40122] = 2, [40125] = 2, [40123] = 3, [40126] = 3, [40124] = 4, [40127] = 4 };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        foreach (var (action, where) in new[] { (FireLine, "Burnt Strike"), (LightningLine, "Burnt Strike"), (Burnout, "Burnout") })
            if (FruLog.Struck(pull, pull.HitsOf(action), Mechanic, where, "Step out of the line through the boss, and further out when it is lightning.") is { } struck) yield return struck;
        if (pull.HitsOf(Blastburn).FirstOrDefault() is { } push
            && FruLog.KnockedOff(pull, push, Mechanic, "Blastburn pushes everyone 15y away from the line. Stand right next to it, level with your tower.") is { } off) yield return off;

        var towers = pull.Hits.Where(h => Towers.ContainsKey(h.Action) && h.SourceAt != null).GroupBy(h => (h.Seq, h.Source))
            .Select(g => (g.First().T, At: g.First().SourceAt!.Value, Needed: Towers[g.First().Action], In: P1Log.Members(pull, g.Select(h => h.Target)))).ToList();
        if (towers.Count != 3 || towers.All(t => t.In.Count >= t.Needed) || !FruLog.Counts(pull, towers[0].T)) yield break;
        var when = towers[0].T;
        var blast = pull.Hits.Where(h => h.Action is Failed or FailedToo && h.T > when - 1 && h.T < when + 5).ToList();
        var shortOf = string.Join(" and ", towers.Where(t => t.In.Count < t.Needed).Select(t => $"the tower for {t.Needed} had {(t.In.Count == 0 ? "nobody" : $"only {t.In.Count}")}"));
        var outside = pull.Party.Where(m => !m.IsTank && towers.All(t => !t.In.Contains(m))).ToList();
        var misplaced = outside.Count == 0 ? Misplaced(ctx, towers.Select(t => (t.At, t.Needed, t.In)).OrderBy(t => t.At.Y).ToList()) : null;
        var crowded = towers.Where(t => t.In.Count > t.Needed).ToList();
        var summary = outside.Count > 0
            ? $"{P1Log.Names(outside)} {P1Log.Were(outside)} not in a tower"
            : misplaced is { } wrong ? $"{wrong.Who.Name} was in the {wrong.Was} tower and belonged in the {wrong.Belonged} one"
            : crowded.Count > 0 ? $"{P1Log.Names(crowded[0].In)} were {crowded[0].In.Count} in a tower for {crowded[0].Needed}" : "A tower was left short";
        var distance = outside.Count == 1 && P1Log.At(pull, outside[0].Id, when) is { } at ? $" {outside[0].Name} was {P1Log.Yalms(Vector2.Distance(at, towers.MinBy(t => Vector2.Distance(t.At, at)).At))} from the middle of the closest one." : "";
        var why = outside.Count > 0 ? "" : misplaced != null ? " Three players always take the same tower, and the other three fill up from the north to the number each needs."
            : " Nobody is named, because the party's spots don't show who belonged elsewhere.";
        if (FruLog.Report(pull, when, Mechanic, summary, $"{char.ToUpperInvariant(shortOf[0])}{shortOf[1..]}, so it blew up on everyone.{distance}{why}", blast, misplaced is { } m ? [m.Who] : outside, misplaced == null ? Confidence.Certain : Confidence.Likely, failed: true) is { } found)
            yield return found with { Until = when + 8 };
    }

    // Three keep one tower each, and south-west, south-east and north-west fill the rest from the north. Elemental
    // parties differ on which of the last two comes first, so there both orders have to say the same.
    private static (Member Who, string Was, string Belonged)? Misplaced(PullContext ctx, List<(Vector2 At, int Needed, List<Member> In)> towers)
    {
        if (FruLog.KnownSpots(ctx) is not { } spots) return null;
        if (ctx.Mana) return Misplaced(spots, towers, [6, 2, 1], [5, 3, 7]);
        var one = Misplaced(spots, towers, [6, 1, 4], [5, 3, 7]);
        return one == Misplaced(spots, towers, [6, 1, 4], [5, 7, 3]) ? one : null;
    }

    private static (Member Who, string Was, string Belonged)? Misplaced(Dictionary<int, Member> spots, List<(Vector2 At, int Needed, List<Member> In)> towers, int[] own, int[] order)
    {
        var flex = new Queue<int>(order);
        var belongs = new Dictionary<Member, int>();
        for (var i = 0; i < 3; i++)
        {
            belongs[spots[own[i]]] = i;
            for (var n = 1; n < towers[i].Needed && flex.Count > 0; n++) belongs[spots[flex.Dequeue()]] = i;
        }
        string[] names = ["northern", "middle", "southern"];
        var wrong = belongs.Where(b => !towers[b.Value].In.Contains(b.Key)).ToList();
        return belongs.Count == 6 && wrong is [var one] && towers.FindIndex(t => t.In.Contains(one.Key)) is >= 0 and var was ? (one.Key, names[was], names[one.Value]) : null;
    }
}
