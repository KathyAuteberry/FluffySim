using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem.Stats;

public enum PracticeAdvice { TooFewPulls, NothingStandsOut, Practise }

// Strategy and Seat are how the player plays that duty, as far as anyone knows.
// Tries are the player's pulls that got as far as the earliest wipe on record to the same scenario's mechanics.
public sealed record Practice(PracticeAdvice Advice, int Pulls, Type? Scenario = null, uint Duty = 0, int Blamed = 0, int Shared = 0, int Tries = 0, DateTimeOffset Last = default,
    string? Strategy = null, PartyRole? Seat = null)
{
    // One blame is bad luck or a wrong verdict; a second is worth a look.
    private const int Enough = 2;

    // `chosen` is the strategy the player set for a duty; `practisable` whether a scenario has a given one.
    public static Practice For(RecordBook book, Func<uint, string?> chosen, Func<Type, string?, bool> practisable)
    {
        if (book.People.FirstOrDefault(p => p.Me) is not { } me) return new(PracticeAdvice.TooFewPulls, 0);
        var mine = book.Pulls.Where(p => p.Party.Contains(me.Id)).ToList();
        if (mine.Count < Rating.SettledPulls) return new(PracticeAdvice.TooFewPulls, mine.Count);

        T? Newest<T>(uint duty, Func<PartySetup, T?> known) => mine.Where(p => p.Territory == duty && p.Setup != null).OrderByDescending(p => p.Start).Select(p => known(p.Setup!)).FirstOrDefault(x => x != null);
        string? Strategy(uint duty) => chosen(duty) ?? Newest(duty, s => s.Strategy);

        var scenarioOf = book.Pulls.Where(p => p.End == PullEnd.Wipe && p.Fault.People.Count > 0).ToDictionary(p => p, PracticeMap.ScenarioFor);
        var worst = mine.Where(p => p.End == PullEnd.Wipe && p.Fault.People.Contains(me.Id) && scenarioOf.GetValueOrDefault(p) != null)
            .GroupBy(p => (Scenario: scenarioOf[p]!, p.Territory)).Where(g => g.Count() >= Enough && practisable(g.Key.Scenario, Strategy(g.Key.Territory)))
            .Select(g => (g.Key, Blamed: g.ToList(), Rating: new Ratings(book.Pulls, p => scenarioOf.GetValueOrDefault(p) == g.Key.Scenario).Of(me.Id)))
            .Where(x => x.Rating.Blame > x.Rating.Expected)
            .OrderBy(x => x.Rating.Value).ThenByDescending(x => x.Blamed.Max(p => p.Start)).FirstOrDefault();
        if (worst.Blamed == null) return new(PracticeAdvice.NothingStandsOut, mine.Count);

        var reached = scenarioOf.Where(x => x.Value == worst.Key.Scenario).Min(x => Ratings.Reached(x.Key));
        return new(PracticeAdvice.Practise, mine.Count, worst.Key.Scenario, worst.Key.Territory, worst.Blamed.Count, worst.Blamed.Count(p => p.Fault.Sharers > 1),
            mine.Count(p => p.Territory == worst.Key.Territory && Ratings.Reached(p) >= reached), worst.Blamed.Max(p => p.Start),
            Strategy(worst.Key.Territory), Newest(worst.Key.Territory, s => s.Seat));
    }

    public string Text(string scenario) => Advice switch
    {
        PracticeAdvice.TooFewPulls => $"Something to practise shows up here after {Rating.SettledPulls} of your own pulls; so far there {(Pulls == 1 ? "is 1" : $"are {Pulls}")}.",
        PracticeAdvice.NothingStandsOut => "Nothing to practise stands out in your pulls right now. Keep it up!",
        _ => $"Worth a little practice: {scenario}. {Blamed} of your {Tries} pulls that got there ended in a wipe blamed on you{(Shared == 0 ? "" : Shared == Blamed ? " and others" : $" ({Shared} of them shared with others)")}, the last on {RecordText.Day(Last)}.",
    };
}
