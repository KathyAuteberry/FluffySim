using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.PrimalRoulette;

public enum UwuPrimal
{
    Garuda,
    Ifrit,
    Titan,
}

public sealed class UwuPrimalRouletteStateOverrides
{
    public UwuPrimal? FirstPrimal { get; set; }
}

public sealed class UwuPrimalRouletteState
{
    // The first primal decides the other two.
    public static readonly IReadOnlyList<UwuPrimal>[] Orders =
    [
        [UwuPrimal.Garuda, UwuPrimal.Ifrit, UwuPrimal.Titan],
        [UwuPrimal.Ifrit, UwuPrimal.Garuda, UwuPrimal.Titan],
        [UwuPrimal.Titan, UwuPrimal.Ifrit, UwuPrimal.Garuda],
    ];

    public IReadOnlyList<UwuPrimal> Order { get; }
    // In the order their Viscous Aetheroplasm goes off.
    public IReadOnlyList<PartyRole> ViscousTargets { get; }
    public IReadOnlyList<PartyRole> EruptionTargets { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Weights { get; }

    public UwuPrimalRouletteState(Rng rng, UwuPrimalRouletteStateOverrides overrides)
    {
        Order = overrides.FirstPrimal is { } first ? Array.Find(Orders, o => o[0] == first)! : rng.NextObj(Orders);
        ViscousTargets = Pick(rng, 3);
        EruptionTargets = Pick(rng, 3);
        Weights = Enumerable.Range(0, 3).Select(_ => Pick(rng, 4)).ToArray();
        DiagnosticLog.Info($"[UwuPrimalRoulette] {string.Join(", ", Order)}; Viscous Aetheroplasm on {string.Join(", ", ViscousTargets)}.");
    }

    private static IReadOnlyList<PartyRole> Pick(Rng rng, int count) => rng.Shuffle(PerRole.All).Take(count).ToArray();
}
