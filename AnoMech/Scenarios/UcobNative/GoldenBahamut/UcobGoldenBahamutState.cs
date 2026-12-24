using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.GoldenBahamut;

public sealed class UcobGoldenBahamutStateOverrides
{
    public Direction?[] ExaflareDirections { get; } = new Direction?[UcobGoldenBahamutScenario.ExaflareAt.Length];
}

public sealed class UcobGoldenBahamutState
{
    public IReadOnlyList<PartyRole> MornAfahTargets { get; }
    public IReadOnlyList<UcobExaflareSet> Exaflares { get; }

    public UcobGoldenBahamutState(Rng rng, UcobGoldenBahamutStateOverrides overrides)
    {
        MornAfahTargets = UcobGoldenBahamutScenario.MornAfahAt.Select(_ => rng.NextObj(PerRole.All)).ToArray();
        Exaflares = UcobGoldenBahamutScenario.ExaflareAt.Select((at, i) => UcobExaflareSet.Roll(rng, at, overrides.ExaflareDirections[i])).ToArray();
        DiagnosticLog.Info($"[UcobGoldenBahamut] Morn Afah on {string.Join(", ", MornAfahTargets)}; Exaflares toward {string.Join(", ", Exaflares.Select(e => e.Direction.Name()))}.");
    }
}
