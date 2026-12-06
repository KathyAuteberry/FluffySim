using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.WakingTitan;

public sealed class UwuWakingTitanStateOverrides
{
    public int? Landing { get; set; }
    public int? HoleSide { get; set; }
}

public sealed class UwuWakingTitanState
{
    public UwuTitanFrame Frame { get; }
    public IReadOnlyList<PartyRole> FirstWeights { get; }
    public IReadOnlyList<PartyRole> SecondWeights { get; }
    // Never the main tank.
    public IReadOnlyList<PartyRole> GaolTargets { get; }

    public UwuWakingTitanState(Rng rng, UwuWakingTitanStateOverrides overrides)
    {
        Frame = new UwuTitanFrame(overrides.Landing ?? rng.NextObj(0, 90, 180, 270), overrides.HoleSide ?? rng.NextObj(1, -1));
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstWeights = order[..4];
        SecondWeights = order[4..];
        GaolTargets = rng.Shuffle(PerRole.All.Where(r => r != PartyRole.MainTank)).Take(3).OrderBy(r => r).ToArray();
        DiagnosticLog.Info($"[UwuWakingTitan] Titan lands at {Frame.Cardinal}, hole on side {Frame.Side}; gaols on {string.Join(", ", GaolTargets)}.");
    }
}
