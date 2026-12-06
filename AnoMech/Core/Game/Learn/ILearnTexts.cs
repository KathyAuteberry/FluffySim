using System.Collections.Generic;

namespace AnoMech.Core.Game.Learn;

// Hand-written Learn Mode instructions a strat gives in place of the generated ones, keyed by the
// order's label (the strat method that issued it). Placeholders: {where}, {dir}, {dist},
// {target}, {action}.
public interface ILearnTexts
{
    IReadOnlyDictionary<string, string> LearnTexts { get; }

    // How close to an order's spot counts as there, and its hint ring's radius; a precise mechanic
    // shrinks it.
    float ReachFor(string label) => PlayerGuidance.DefaultReachTolerance;
}
