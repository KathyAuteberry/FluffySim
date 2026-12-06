using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DmuNative.Orchestra;

public sealed class DmuOrchestraState
{
    // The enmity-1 tank: takes both Flares and, under an invulnerability, Chaotic Holy. The other
    // tank carries Flare Diffusion to the edge. The second Orchestra swaps them.
    public PartyRole InvulnTank { get; }
    public PartyRole DiffusionTank => InvulnTank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
    public IReadOnlyList<PartyRole> FirstHolies { get; }
    public IReadOnlyList<PartyRole> SecondHolies { get; }
    public IReadOnlyList<DmuFellForces.Targets> Volleys { get; }

    public DmuOrchestraState(Rng rng, bool second)
    {
        InvulnTank = second ? PartyRole.OffTank : PartyRole.MainTank;
        var nonTanks = rng.Shuffle(Enumerable.Range(2, 6).Select(i => (PartyRole)i)).ToArray();
        FirstHolies = nonTanks[..3];
        SecondHolies = nonTanks[3..];
        Volleys = DmuFellForces.Roll(rng, second ? 3 : 2);
    }
}
