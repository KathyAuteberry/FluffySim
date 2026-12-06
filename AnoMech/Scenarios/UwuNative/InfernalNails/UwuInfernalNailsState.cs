using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.InfernalNails;

public sealed class UwuInfernalNailsStateOverrides
{
    public int? NailRotation { get; set; }
    public PartyRole? SearingWindHealer { get; set; }
    public PartyRole? CycloneSearingWindHealer { get; set; }
}

public sealed class UwuInfernalNailsState
{
    public int NailRotation { get; }
    public PartyRole SearingWindHealer { get; }
    // The two Searing Winds around the first Crimson Cyclone go to different healers, this one first;
    // which healer is independent of the first Searing Wind.
    public PartyRole CycloneSearingWindHealer { get; }
    public PartyRole LastSearingWindHealer => CycloneSearingWindHealer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
    public PartyRole FettersDps { get; }
    // Never a Searing Wind holder.
    public PartyRole FlamingCrushTarget { get; }
    // Indices into UwuNails.Bearings in the order the party destroys the nails; the strat sets it.
    // The second Crimson Cyclone dashes from the nails in that order, the real Ifrit first.
    public IReadOnlyList<int> NailKillOrder { get; set; }

    public UwuInfernalNailsState(Rng rng, UwuInfernalNailsStateOverrides overrides)
    {
        NailRotation = overrides.NailRotation ?? rng.NextObj(UwuNails.Rotations);
        SearingWindHealer = overrides.SearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        CycloneSearingWindHealer = overrides.CycloneSearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        FettersDps = rng.NextDpsRole();
        FlamingCrushTarget = rng.NextObj(PerRole.All.Where(r => r is not (PartyRole.RegenHealer or PartyRole.ShieldHealer)).ToArray());
        NailKillOrder = rng.Shuffle(Enumerable.Range(0, 4)).ToArray();
        DiagnosticLog.Info($"[UwuInfernalNails] Nails rotated {NailRotation}; Searing Wind on {SearingWindHealer}, then {CycloneSearingWindHealer} and {LastSearingWindHealer}; Infernal Fetters on {FettersDps}; Flaming Crush on {FlamingCrushTarget}.");
    }

    public IReadOnlyList<int> DashBearings => NailKillOrder.Select(i => UwuNails.Bearings(NailRotation)[i]).ToArray();
}
