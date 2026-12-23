using AnoMech.Core;

namespace AnoMech.Scenarios.UcobNative.Exaflares;

public sealed class UcobExaflaresStateOverrides
{
    public Direction? Direction { get; set; }
}

public sealed class UcobExaflaresState
{
    public UcobExaflareSet Set { get; }

    public UcobExaflaresState(Rng rng, UcobExaflaresStateOverrides overrides)
    {
        Set = UcobExaflareSet.Roll(rng, UcobExaflaresScenario.ExaflareAt, overrides.Direction);
        DiagnosticLog.Info($"[UcobExaflares] toward {Set.Direction.Name()}; lanes {string.Join(", ", Set.LaneOrder)}.");
    }
}
