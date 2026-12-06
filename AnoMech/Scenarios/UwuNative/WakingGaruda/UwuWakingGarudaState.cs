using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UwuNative.WakingGaruda;

public sealed class UwuWakingGarudaState
{
    public IReadOnlyList<Vector3> SatinPlumes { get; }
    public IReadOnlyList<PartyRole> SatinPlumeTargets { get; }

    public UwuWakingGarudaState(Rng rng)
    {
        SatinPlumes = rng.Shuffle(Friction.UwuFrictionState.SatinPlumeSpots).Take(4).ToArray();
        SatinPlumeTargets = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UwuWakingGaruda] Satin plumes at {string.Join(" ", SatinPlumes)}.");
    }
}
