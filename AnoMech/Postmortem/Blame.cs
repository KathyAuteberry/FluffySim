using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Postmortem;

// Splits a failure between the people involved, each with where they stood and where the strategy
// wanted them. A share is how much worse things got because that player wasn't on their spot.
public static class Blame
{
    // `badness` takes the positions in the order given and grows as the failure gets worse.
    public static IReadOnlyList<(Member Who, float Share)> Split(IReadOnlyList<(Member Who, Vector2 Stood, Vector2 Spot)> people, Func<IReadOnlyList<Vector2>, float> badness)
    {
        var shares = new float[people.Count];
        var orders = Orders(Enumerable.Range(0, people.Count).ToList()).ToList();
        foreach (var order in orders)
        {
            var at = people.Select(p => p.Spot).ToArray();
            var before = badness(at);
            foreach (var i in order)
            {
                at[i] = people[i].Stood;
                var after = badness(at);
                shares[i] += (after - before) / orders.Count;
                before = after;
            }
        }
        return people.Select((p, i) => (p.Who, shares[i])).ToList();
    }

    // Everyone whose share comes near the largest one. Empty when nobody was off in a way that mattered.
    public static IReadOnlyList<Member> Culprits(IReadOnlyList<(Member Who, float Share)> shares, float least = 0.5f)
    {
        var most = shares.Max(s => s.Share);
        return most < least ? [] : shares.Where(s => s.Share >= MathF.Max(least, most * 0.6f)).OrderByDescending(s => s.Share).Select(s => s.Who).ToList();
    }

    private static IEnumerable<List<int>> Orders(List<int> items)
        => items.Count == 0 ? [[]] : items.SelectMany(i => Orders(items.Where(x => x != i).ToList()).Select(rest => rest.Prepend(i).ToList()));
}
