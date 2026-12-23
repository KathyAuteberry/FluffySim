using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Stats;

public sealed record MechanicCount(string Mechanic, int Times, DateTimeOffset Last);

public sealed record Tally(int Pulls, int Wipes, int Clears, int Alone, int Shared, int Certain, int Likely, int Corrected, DateTimeOffset First, DateTimeOffset Last, IReadOnlyList<MechanicCount> Mechanics)
{
    public int BlamedFor => Alone + Shared;

    public static Tally Of(int person, IReadOnlyList<SavedPull> pulls)
    {
        var blamed = pulls.Where(p => p.End == PullEnd.Wipe && p.Fault.People.Contains(person)).ToList();
        return new(pulls.Count, pulls.Count(p => p.End == PullEnd.Wipe), pulls.Count(p => p.End == PullEnd.Clear),
            blamed.Count(p => p.Fault.Sharers <= 1), blamed.Count(p => p.Fault.Sharers > 1),
            blamed.Count(p => p.Correction == null && p.Certain), blamed.Count(p => p.Correction == null && !p.Certain), blamed.Count(p => p.Correction != null),
            pulls.Count == 0 ? default : pulls.Min(p => p.Start), pulls.Count == 0 ? default : pulls.Max(p => p.Start),
            blamed.GroupBy(p => p.Mechanic == "" ? "Unknown mechanic" : p.Mechanic).Select(g => new MechanicCount(g.Key, g.Count(), g.Max(p => p.Start)))
                .OrderByDescending(m => m.Times).ThenByDescending(m => m.Last).ToList());
    }
}

public sealed record DutyRating(uint Territory, Rating Rating);

public sealed record DutyStats(uint Territory, Tally Tally, Rating Rating);

public sealed record PersonStats(int Id, string Name, bool Me, Tally Total, Rating Rating, IReadOnlyList<DutyStats> Duties)
{
    public IReadOnlyList<DutyRating> ByDuty { get; } = Duties.Select(d => new DutyRating(d.Territory, d.Rating)).ToList();

    public static PersonStats Of(RecordBook book, Person person, Ratings? ratings = null)
    {
        ratings ??= new(book.Pulls);
        var together = book.Pulls.Where(p => p.Party.Contains(person.Id)).ToList();
        return new(person.Id, person.FullName, person.Me, Tally.Of(person.Id, together), ratings.Of(person.Id),
            together.GroupBy(p => p.Territory).Select(g => new DutyStats(g.Key, Tally.Of(person.Id, g.ToList()), ratings.Of(person.Id, g.Key))).OrderByDescending(d => d.Tally.Pulls).ToList());
    }

    public static List<PersonStats> Of(RecordBook book, IEnumerable<ulong> contentIds)
    {
        var people = contentIds.Select(book.Get).OfType<Person>().Where(p => !p.Me).ToList();
        if (people.Count == 0) return [];
        var ratings = new Ratings(book.Pulls);
        return people.Select(p => Of(book, p, ratings)).Where(s => s.Total.Pulls > 0).ToList();
    }
}

// Rating is for the duty the list is narrowed to, Overall and ByDuty never are.
public sealed record PersonRow(int Id, string Name, bool Me, int Pulls, int BlamedFor, Rating Rating, Rating Overall, IReadOnlyList<DutyRating> ByDuty, DateTimeOffset Last)
{
    public static List<PersonRow> All(RecordBook book, uint? duty = null)
    {
        var ratings = new Ratings(book.Pulls);
        var counts = new Dictionary<int, (int Pulls, int BlamedFor, DateTimeOffset Last)>();
        foreach (var pull in book.Pulls.Where(p => duty == null || p.Territory == duty))
            foreach (var id in pull.Party)
            {
                var c = counts.GetValueOrDefault(id);
                counts[id] = (c.Pulls + 1, c.BlamedFor + (pull.End == PullEnd.Wipe && pull.Fault.People.Contains(id) ? 1 : 0), pull.Start > c.Last ? pull.Start : c.Last);
            }
        var duties = book.Pulls.Select(p => p.Territory).Distinct().ToList();
        List<DutyRating> ByDuty(int person) => duties.Select(d => new DutyRating(d, ratings.Of(person, d))).Where(d => d.Rating.Pulls > 0).OrderByDescending(d => d.Rating.Pulls).ThenBy(d => d.Territory).ToList();
        return book.People.Where(p => counts.ContainsKey(p.Id)).Select(p => new PersonRow(p.Id, p.FullName, p.Me, counts[p.Id].Pulls, counts[p.Id].BlamedFor, ratings.Of(p.Id, duty), ratings.Of(p.Id), ByDuty(p.Id), counts[p.Id].Last))
            .OrderByDescending(r => r.Last).ThenByDescending(r => r.Pulls).ToList();
    }
}
