using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem;

public interface IMechanicCheck
{
    uint Territory { get; }

    // Moments where the strategy puts each role on its own spot; they settle which tank and which
    // melee is which. T must be a time the spots are held, not walked to.
    IEnumerable<SeatHint> SeatHints(Pull pull) => [];

    IEnumerable<Finding> Check(PullContext ctx);
}

public sealed record SeatHint(double T, Func<PartyRole, Vector2?> Spot);

// Strategy is the group the party plays by, as IScenarioAi.Group names it, or null when nobody knows.
public sealed record PullContext(Pull Pull, string? Strategy = null, TrineVersion? Trine = null);

// What a log can't say: the strategy group, and which seat the player who recorded it has.
public sealed record PartySetup(string? Strategy = null, PartyRole? Seat = null, TrineVersion? Trine = null);
