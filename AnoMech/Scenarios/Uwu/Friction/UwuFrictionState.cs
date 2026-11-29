using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.Friction;

public sealed class UwuFrictionState
{
    public IReadOnlyList<PartyRole> FrictionTargets { get; }

    public UwuFrictionState(Rng rng)
    {
        FrictionTargets = [rng.NextRole(), rng.NextRole()];
        DiagnosticLog.Info($"[UwuFriction] Friction on {string.Join(", ", FrictionTargets)}.");
    }
}
