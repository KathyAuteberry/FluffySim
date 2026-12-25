using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Stats;

// How often somebody was blamed (Blame) against how often an average person on record would have been
// after getting as far in the same pulls (Expected). Both count recent pulls more.
public readonly record struct Rating(double Blame, double Expected, int Pulls)
{
    public const int Average = 1000;
    // Fewer than this and the number still says little about the person.
    public const int SettledPulls = 30;
    // What everybody starts with on both sides, so one bad evening doesn't sink a newcomer.
    private const double HeadStart = 4;
    private const double PerHalving = 200;

    public int Clears { get; init; }
    public int OnePullClears { get; init; }

    public bool Settled => Pulls >= SettledPulls;
    public int Value => (int)Math.Round(Math.Max(0, Average - PerHalving * Math.Log2((Blame + HeadStart) / (Expected + HeadStart))));
}

// Everyone's Fluffiness, as the player sees it called: how reliably they get through mechanics, worked out from the pulls alone, so a changed verdict or formula needs no conversion.
// At each moment a wipe was blamed on somebody, that blame is what everyone who got at least that far in the
// duty was up against. It is spread evenly over them, so a mechanic many fail expects more of everybody, and
// getting past it is worth more, and a clear, which is past everything, most of all. A pull stops counting once it is lost: what comes after proves nothing.
public sealed class Ratings
{
    // Pulls of one person until an older one counts half.
    private const double HalfLife = 100;
    private const double Likely = 0.5;
    // A one-pull clear earns this much of the clear again: noticeable, but mostly the whole party's doing.
    private const double OnePullBonus = 0.5;

    private readonly List<(SavedPull Pull, double Expected)> newestFirst;
    private readonly Dictionary<uint, Dictionary<int, Rating>> known = [];
    private readonly Func<SavedPull, bool> about;

    // `about` narrows it to the blame of some pulls. The others still show who got past those.
    public Ratings(IEnumerable<SavedPull> pulls, Func<SavedPull, bool>? about = null)
    {
        this.about = about ?? (_ => true);
        newestFirst = pulls.OrderBy(p => p.Start).GroupBy(p => p.Territory).SelectMany(Expect).OrderByDescending(x => x.Pull.Start).ThenBy(x => x.Pull.Territory).ToList();
    }

    // Without a duty, over all of them together.
    public Rating Of(int person, uint? duty = null)
    {
        if (!known.TryGetValue(duty ?? 0, out var all)) known[duty ?? 0] = all = Rate(duty);
        return all.GetValueOrDefault(person);
    }

    private Dictionary<int, Rating> Rate(uint? duty)
    {
        var all = new Dictionary<int, Rating>();
        foreach (var (pull, expected) in newestFirst.Where(x => duty == null || x.Pull.Territory == duty))
            foreach (var person in pull.Party)
            {
                var r = all.GetValueOrDefault(person);
                var weight = Math.Pow(0.5, r.Pulls / HalfLife);
                all[person] = new(r.Blame + weight * Blame(pull, person), r.Expected + weight * expected, r.Pulls + 1)
                {
                    Clears = r.Clears + (pull.End == PullEnd.Clear ? 1 : 0),
                    OnePullClears = r.OnePullClears + (pull.OnePullClear ? 1 : 0),
                };
            }
        return all;
    }

    private IEnumerable<(SavedPull Pull, double Expected)> Expect(IEnumerable<SavedPull> duty)
    {
        var ends = duty.GroupBy(Reached).OrderBy(g => g.Key).ToList();
        var seats = ends.Sum(g => g.Sum(p => p.Party.Count));
        var expected = 0.0;
        foreach (var end in ends)
        {
            if (seats > 0) expected += end.Sum(p => p.Party.Sum(x => Blame(p, x))) / seats;
            foreach (var pull in end) yield return (pull, pull.OnePullClear ? expected * (1 + OnePullBonus) : expected);
            seats -= end.Sum(p => p.Party.Count);
        }
    }

    private double Blame(SavedPull pull, int person)
        => pull.End != PullEnd.Wipe || !about(pull) || !pull.Fault.People.Contains(person) ? 0
            : (pull.Correction != null || pull.Certain ? 1 : Likely) / Math.Max(1, pull.Fault.Sharers);

    // How far into the pull people still had a fair chance: up to its cause, or the first death when none was found.
    internal static double Reached(SavedPull pull)
    {
        // A fast clear may be shorter than another party's late wipe.
        if (pull.End == PullEnd.Clear) return double.PositiveInfinity;
        if (pull.Detail is not { } detail) return pull.Length;
        var steps = pull.Mechanic != "" && detail.Chain.Count > 0 ? detail.Chain : detail.Deaths;
        return steps.Count > 0 ? steps[0].T : pull.Length;
    }
}
