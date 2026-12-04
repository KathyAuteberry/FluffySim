using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.WaveCannon2;

// Per-run randomized assignments the scenario and AI consume. Filled in the ctor
// (apply override if set, otherwise pick at random) so Run stays deterministic
// for the duration of one play.
public sealed class TopWaveCannon2State
{
    private readonly Rng rng = Rng.Detached;

    public RoleList ProteanOrder { get; }
    public PartyRole WildChargeTarget { get; }
    
    public bool InFirst { get; }

    public TopWaveCannon2State(Rng rng, SimParty party, TopWaveCannon2StateOverrides overrides)
    {
        this.rng = rng;
        ProteanOrder = overrides.ProteanOrder is { } pinnedProteanOrder
            ? new RoleList(party, pinnedProteanOrder)
            : RoleList.Random(rng, party);
        WildChargeTarget = overrides.WildChargeTarget ?? rng.NextRole();
        InFirst = overrides.InFirst ?? rng.NextBool();
    }

    // Network-replay constructor: reconstructs only InFirst, the sole field
    // TopWaveCannon2Ai reads. ProteanOrder/WildChargeTarget are harmless
    // placeholders -- the Ai never touches them, only the scenario's own
    // (host-only) damage resolution does.
    private TopWaveCannon2State(bool inFirst)
    {
        ProteanOrder = RoleList.Empty();
        WildChargeTarget = default;
        InFirst = inFirst;
    }

    public static TopWaveCannon2State FromNetworkReplay(bool inFirst) => new(inFirst);
}
