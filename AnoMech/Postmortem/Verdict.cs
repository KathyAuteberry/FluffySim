using System.Collections.Generic;

namespace AnoMech.Postmortem;

// Cause is null when no finding explains the wipe well enough; FirstDeath then says what little is known.
// Chain runs from the cause to the wipe. Others are mistakes that didn't decide this pull.
public sealed record Verdict(Pull Pull, Finding? Cause, IReadOnlyList<Finding> Chain, IReadOnlyList<Finding> Others, Finding? Suspect, Death? FirstDeath)
{
    public DeathReason? FirstDeathReason { get; init; }
}
