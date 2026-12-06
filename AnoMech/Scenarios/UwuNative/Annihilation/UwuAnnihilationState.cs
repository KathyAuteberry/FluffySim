using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.Annihilation;

public sealed class UwuAnnihilationStateOverrides
{
    public bool? TitanWest { get; set; }
    public PartyRole? SearingWindHealer { get; set; }
}

public sealed class UwuAnnihilationState
{
    // Titan takes one southern corner and Ifrit the other.
    public bool TitanWest { get; }
    public float Side => TitanWest ? 1f : -1f;
    public PartyRole FlamingCrushTarget { get; }
    public PartyRole SearingWindHealer { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Weights { get; }

    public UwuAnnihilationState(Rng rng, UwuAnnihilationStateOverrides overrides)
    {
        TitanWest = overrides.TitanWest ?? rng.NextBool();
        FlamingCrushTarget = rng.NextRole();
        SearingWindHealer = overrides.SearingWindHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        Weights = Enumerable.Range(0, 3).Select(_ => (IReadOnlyList<PartyRole>)rng.Shuffle(PerRole.All).Take(4).ToArray()).ToArray();
        DiagnosticLog.Info($"[UwuAnnihilation] Titan {(TitanWest ? "south-west" : "south-east")}, Flaming Crush on {FlamingCrushTarget}, Searing Wind on {SearingWindHealer}.");
    }
}
