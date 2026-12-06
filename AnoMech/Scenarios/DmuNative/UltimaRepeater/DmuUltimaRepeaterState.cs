using System.Collections.Generic;

namespace AnoMech.Scenarios.DmuNative.UltimaRepeater;

public sealed class DmuUltimaRepeaterState(Rng rng, int volleys)
{
    public IReadOnlyList<DmuFellForces.Targets> Volleys { get; } = DmuFellForces.Roll(rng, volleys);
}
