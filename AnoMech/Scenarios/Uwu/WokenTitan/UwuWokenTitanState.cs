using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.WokenTitan;

public sealed class UwuWokenTitanStateOverrides
{
    public int? Landing { get; set; }
}

public sealed class UwuWokenTitanState
{
    // The party gathers on the side the gaol chain left Titan.
    public UwuTitanFrame Frame { get; }
    // UNVERIFIED which players: every logged pull shows two puddles per set.
    public IReadOnlyList<PartyRole> FirstWeights { get; }
    public IReadOnlyList<PartyRole> SecondWeights { get; }

    public UwuWokenTitanState(Rng rng, UwuWokenTitanStateOverrides overrides)
    {
        Frame = new UwuTitanFrame(overrides.Landing ?? rng.NextObj(0, 90, 180, 270), rng.NextObj(1, -1));
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstWeights = order[..2];
        SecondWeights = order[2..4];
        DiagnosticLog.Info($"[UwuWokenTitan] Titan at {Frame.Cardinal}; weights on {string.Join(", ", FirstWeights)} then {string.Join(", ", SecondWeights)}.");
    }
}
