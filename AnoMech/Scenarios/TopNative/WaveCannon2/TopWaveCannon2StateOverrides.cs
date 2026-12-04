using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.WaveCannon2;

// User-controlled overrides for TopWaveCannon2State's randomized fields. Bound
// by the scenario's settings UI; null/default values leave the field randomized
// at scenario start. The state ctor consumes this directly.
public sealed class TopWaveCannon2StateOverrides
{
    // Cosmo Arrow: true = In first, false = Out first, null = randomized.
    public bool? InFirst { get; set; }

    internal IReadOnlyList<PartyRole>? ProteanOrder { get; set; }
    internal PartyRole? WildChargeTarget { get; set; }
}
