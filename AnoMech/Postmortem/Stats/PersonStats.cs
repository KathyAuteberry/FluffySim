using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Stats;

public sealed record MechanicCount(string Mechanic, int Times, DateTimeOffset Last);

public sealed record Tally(int Pulls, int Wipes, int Clears, int Alone, int Shared, int Certain, int Likely, int Corrected, DateTimeOffset First, DateTimeOffset Last, IReadOnlyList<MechanicCount> Mechanics)
{
    public int Decided => Alone + Shared;

    public static Tally Of(int person, IReadOnlyList<SavedPull> pulls)
    {
        var decided = pulls.Where(p => p.End == PullEnd.Wipe && p.Fault.People.Contains(person)).ToList();
        return new(pulls.Count, pulls.Count(p => p.End == PullEnd.Wipe), pulls.Count(p => p.End == PullEnd.Clear),
            decided.Count(p => p.Fault.Sharers <= 1), decided.Count(p => p.Fault.Sharers > 1),
            decided.Count(p => p.Correction == null && p.Certain), decided.Count(p => p.Correction == null && !p.Certain), decided.Count(p => p.Correction != null),
            pulls.Count == 0 ? default : pulls.Min(p => p.Start), pulls.Count == 0 ? default : pulls.Max(p => p.Start),
            decided.GroupBy(p => p.Mechanic == "" ? "Unknown mechanic" : p.Mechanic).Select(g => new MechanicCount(g.Key, g.Count(), g.Max(p => p.Start)))
                .OrderByDescending(m => m.Times).ThenByDescending(m => m.Last).ToList());
    }
}

// Mine is the player's own count over the same pulls. Others is the share of pulls that everyone
// else on record decided, per person and pull; null when there is too little to compare with.
public sealed record PersonStats(int Id, string Name, bool Me, Tally Total, IReadOnlyList<(uint Territory, Tally Tally)> Duties, int Mine, double? Others)
{
    // Below this a percentage says more about luck than about the person.
    public const int EnoughPulls = 20;

    public bool Enough => Total.Pulls >= EnoughPulls;

    public static PersonStats Of(RecordBook book, Person person)
    {
        var together = book.Pulls.Where(p => p.Party.Contains(person.Id)).ToList();
        var me = book.People.Where(p => p.Me).Select(p => p.Id).ToHashSet();
        int seats = 0, decided = 0;
        foreach (var pull in book.Pulls)
            foreach (var other in pull.Party)
            {
                if (other == person.Id || me.Contains(other)) continue;
                seats++;
                if (pull.End == PullEnd.Wipe && pull.Fault.People.Contains(other)) decided++;
            }
        return new(person.Id, person.FullName, person.Me, Tally.Of(person.Id, together),
            together.GroupBy(p => p.Territory).Select(g => (g.Key, Tally.Of(person.Id, g.ToList()))).OrderByDescending(d => d.Item2.Pulls).ToList(),
            together.Count(p => p.End == PullEnd.Wipe && p.Fault.People.Any(me.Contains)),
            seats >= EnoughPulls * 5 ? (double)decided / seats : null);
    }
}

public sealed record PersonRow(int Id, string Name, bool Me, int Pulls, int Decided, DateTimeOffset Last)
{
    public static List<PersonRow> All(RecordBook book, uint? duty = null)
    {
        var counts = new Dictionary<int, (int Pulls, int Decided, DateTimeOffset Last)>();
        foreach (var pull in book.Pulls.Where(p => duty == null || p.Territory == duty))
            foreach (var id in pull.Party)
            {
                var c = counts.GetValueOrDefault(id);
                counts[id] = (c.Pulls + 1, c.Decided + (pull.End == PullEnd.Wipe && pull.Fault.People.Contains(id) ? 1 : 0), pull.Start > c.Last ? pull.Start : c.Last);
            }
        return book.People.Where(p => counts.ContainsKey(p.Id)).Select(p => new PersonRow(p.Id, p.FullName, p.Me, counts[p.Id].Pulls, counts[p.Id].Decided, counts[p.Id].Last))
            .OrderByDescending(r => r.Last).ThenByDescending(r => r.Pulls).ToList();
    }
}
