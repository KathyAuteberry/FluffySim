using System.Collections.Generic;

namespace AnoMech.Postmortem;

// Cause is null when no finding explains the wipe well enough; FirstDeath then says what little is known.
// Chain runs from the cause to the wipe. Others are mistakes that didn't decide this pull.
public sealed record Verdict(Pull Pull, Finding? Cause, IReadOnlyList<Finding> Chain, IReadOnlyList<Finding> Others, Finding? Suspect, Death? FirstDeath)
{
    // Mistakes among Others that would have ended the pull by themselves, made before it fell apart.
    public IReadOnlyList<Finding> AlsoDecisive { get; init; } = [];
    public DeathReason? FirstDeathReason { get; init; }
    public IReadOnlyList<TakenAlone> TakenAlone { get; init; } = [];
    // How a first mistake grew into a wipe much later, in one sentence; empty when there is nothing to tell.
    public string Aftermath { get; init; } = "";
}
