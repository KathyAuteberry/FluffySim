using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.InfernalNails;

public sealed class UwuInfernalNailsStateOverrides
{
    public int? NailRotation { get; set; }
    public PartyRole? SearingWindHealer { get; set; }
}

public sealed class UwuInfernalNailsState
{
    public int NailRotation { get; }
    public PartyRole SearingWindHealer { get; }
    public PartyRole FettersDps { get; }
    // Indices into UwuNails.Bearings in the order the party destroys the nails; the strat sets it.
    public IReadOnlyList<int> NailKillOrder { get; set; }

    public UwuInfernalNailsState(Rng rng, UwuInfernalNailsStateOverrides overrides)
    {
        NailRotation = overrides.NailRotation ?? rng.NextObj(UwuNails.Rotations);
        SearingWindHealer = overrides.SearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        FettersDps = rng.NextDpsRole();
        NailKillOrder = rng.Shuffle(Enumerable.Range(0, 4)).ToArray();
        DiagnosticLog.Info($"[UwuInfernalNails] Nails rotated {NailRotation}; Searing Wind on {SearingWindHealer}; Infernal Fetters on {FettersDps}.");
    }
}
