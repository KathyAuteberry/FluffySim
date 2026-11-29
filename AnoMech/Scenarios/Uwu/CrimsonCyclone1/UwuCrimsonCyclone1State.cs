using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone1;

public sealed class UwuCrimsonCyclone1StateOverrides
{
    public int? NailRotation { get; set; }
    public PartyRole? FirstSearingWindHealer { get; set; }
}

public sealed class UwuCrimsonCyclone1State
{
    // Where the nails stood: the party's spot keys off the last one destroyed.
    public int NailRotation { get; }
    public PartyRole FirstSearingWindHealer { get; }
    public PartyRole SecondSearingWindHealer => FirstSearingWindHealer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
    // Never a Searing Wind holder.
    public PartyRole FlamingCrushTarget { get; }

    public UwuCrimsonCyclone1State(Rng rng, UwuCrimsonCyclone1StateOverrides overrides)
    {
        NailRotation = overrides.NailRotation ?? rng.NextObj(UwuNails.Rotations);
        FirstSearingWindHealer = overrides.FirstSearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        FlamingCrushTarget = rng.NextObj(PerRole.All.Where(r => r is not (PartyRole.RegenHealer or PartyRole.ShieldHealer)).ToArray());
        DiagnosticLog.Info($"[UwuCrimsonCyclone1] Nails rotated {NailRotation}; Searing Wind on {FirstSearingWindHealer} then {SecondSearingWindHealer}; Flaming Crush on {FlamingCrushTarget}.");
    }
}
