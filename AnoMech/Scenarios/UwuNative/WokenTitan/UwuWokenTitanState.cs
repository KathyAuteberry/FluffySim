using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.WokenTitan;

public sealed class UwuWokenTitanStateOverrides
{
    public int? Landing { get; set; }
    public int? Jump { get; set; }
    public PartyRole? GaolHealer { get; set; }
}

public sealed class UwuWokenTitanState
{
    public static readonly int[] Cardinals = [0, 90, 180, 270];

    // Positions read as if Titan stood north; local west is the side the party stacks on.
    public UwuTitanFrame Frame { get; }
    // UNVERIFIED which players: every logged pull shows two puddles per set.
    public IReadOnlyList<PartyRole> FirstWeights { get; }
    public IReadOnlyList<PartyRole> SecondWeights { get; }
    // Titan's second jump never lands on the cardinal he stands on.
    public int Jump { get; }
    public PartyRole GaolHealer { get; }

    public UwuWokenTitanState(Rng rng, UwuWokenTitanStateOverrides overrides)
    {
        var landing = overrides.Landing is { } l && l != overrides.Jump ? l : rng.NextObj(Cardinals.Where(c => c != overrides.Jump).ToArray());
        Frame = new UwuTitanFrame(landing, 1);
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstWeights = order[..2];
        SecondWeights = order[2..4];
        Jump = overrides.Jump ?? rng.NextObj(Cardinals.Where(c => c != landing).ToArray());
        GaolHealer = overrides.GaolHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        DiagnosticLog.Info($"[UwuWokenTitan] Titan at {Frame.Cardinal} jumps to {Jump}; weights on {string.Join(", ", FirstWeights)} then {string.Join(", ", SecondWeights)}; gaol on {GaolHealer}.");
    }
}
