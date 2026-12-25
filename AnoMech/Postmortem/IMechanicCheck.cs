using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem;

public interface IMechanicCheck
{
    uint Territory { get; }

    // The strategy group a pull shows the party plays by, or null when it shows none. What the player said
    // or picked comes before it.
    string? Strategy(Pull pull) => null;

    // The same, where another strategy looks alike so far: only ever a guess.
    string? Resembles(Pull pull) => null;

    // Moments where the strategy puts each role on its own spot; they settle which tank and which
    // melee is which. T must be a time the spots are held, not walked to.
    IEnumerable<SeatHint> SeatHints(PullContext ctx) => [];

    IEnumerable<Finding> Check(PullContext ctx);

    // Who took a hit alone that was meant to be shared, to spare the others. It is never held against them.
    IEnumerable<TakenAlone> TakenAlone(Pull pull) => [];
}

public sealed record TakenAlone(double T, Member Who, string Attack, IReadOnlyList<Member> Spared);

public sealed record SeatHint(double T, Func<PartyRole, Vector2?> Spot);

// Strategy is the group the party plays by, as IScenarioAi.Group names it, or null when nobody knows.
// Without it nobody may be named, or given a seat, for being off a spot that only one strategy has.
public sealed record PullContext(Pull Pull, string? Strategy = null, TrineVersion? Trine = null)
{
    public const string ManaGroup = "Mana", ElementalGroup = "Elemental";

    public bool Mana => Strategy == ManaGroup;
    public bool Elemental => Strategy == ElementalGroup;

    // The strategy is only what the pull resembles or what was last picked in the simulator; nothing confirms it.
    public bool StrategyIsGuess { get; init; }

    // Dancing Mad's Graven Image 1 and 2 are the same in Mana's strategy and in Megabin, so there the spots
    // hold whichever of the two is played.
    public bool OpeningShown { get; init; }
    public bool YanOpening => Mana || OpeningShown;
}

// What a log can't say: the strategy group, and which seat the player who recorded it has.
// LastPicked is the group last practised in the simulator, for when neither Strategy nor the pull tells.
public sealed record PartySetup(string? Strategy = null, PartyRole? Seat = null, TrineVersion? Trine = null, string? LastPicked = null);
