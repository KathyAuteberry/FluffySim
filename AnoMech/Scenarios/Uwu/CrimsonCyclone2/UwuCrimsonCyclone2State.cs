using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone2;

public sealed class UwuCrimsonCyclone2StateOverrides
{
    public int? NailRotation { get; set; }
    public PartyRole? SearingWindHealer { get; set; }
}

public sealed class UwuCrimsonCyclone2State
{
    public int NailRotation { get; }
    // The healer still carrying the last Searing Wind.
    public PartyRole SearingWindHealer { get; }
    // Indices into UwuNails.Bearings in the order the party destroyed the nails; the strat sets it.
    // The Ifrits dash in that order, the real one first.
    public IReadOnlyList<int> NailKillOrder { get; set; }

    public UwuCrimsonCyclone2State(Rng rng, UwuCrimsonCyclone2StateOverrides overrides)
    {
        NailRotation = overrides.NailRotation ?? rng.NextObj(UwuNails.Rotations);
        SearingWindHealer = overrides.SearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        NailKillOrder = rng.Shuffle(Enumerable.Range(0, 4)).ToArray();
        DiagnosticLog.Info($"[UwuCrimsonCyclone2] Nails rotated {NailRotation}; Searing Wind on {SearingWindHealer}.");
    }

    public IReadOnlyList<int> DashBearings => NailKillOrder.Select(i => UwuNails.Bearings(NailRotation)[i]).ToArray();
}
