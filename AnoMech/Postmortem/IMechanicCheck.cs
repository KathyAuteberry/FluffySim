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

// Strategy answers "which strategy does the player use for this scenario?" with the name of an
// IScenarioAi, or null when the player never picked one.
public sealed record PullContext(Pull Pull, Func<Type, string?> Strategy);
