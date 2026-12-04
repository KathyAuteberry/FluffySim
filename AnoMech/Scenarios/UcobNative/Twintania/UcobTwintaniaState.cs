using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Twintania;

public sealed class UcobTwintaniaStateOverrides
{
    public PartyRole? FirstFireball { get; set; }
    public PartyRole? SecondFireball { get; set; }
    public PartyRole? FirstHatch { get; set; }
    public PartyRole? SecondHatch { get; set; }
    public PartyRole? RandomLiquidHell { get; set; }
}

public sealed class UcobTwintaniaState
{
    public static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    public static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, .. Dps];

    public PartyRole FirstFireball { get; }
    public PartyRole SecondFireball { get; }
    public PartyRole FirstHatch { get; }
    public PartyRole SecondHatch { get; }
    public IReadOnlyList<PartyRole> FirstHatchPair { get; }
    public IReadOnlyList<PartyRole> SecondHatchPair { get; }
    // The set nobody can bait, in the third part.
    public PartyRole RandomLiquidHell { get; }
    // The first four living players of each order get the Twisters.
    public IReadOnlyList<IReadOnlyList<PartyRole>> Twisters { get; }
    // One order per puddle of a baited set: the first who is far enough out gets it.
    public IReadOnlyList<IReadOnlyList<PartyRole>> LiquidHellOrders { get; }

    public UcobTwintaniaState(Rng rng, UcobTwintaniaStateOverrides overrides)
    {
        FirstFireball = overrides.FirstFireball ?? rng.NextObj(NonTanks);
        SecondFireball = overrides.SecondFireball ?? rng.NextObj(NonTanks);
        FirstHatch = overrides.FirstHatch ?? rng.NextObj(Dps);
        SecondHatch = overrides.SecondHatch ?? rng.NextObj(Dps);
        FirstHatchPair = rng.Shuffle(Dps).Take(2).ToArray();
        SecondHatchPair = rng.Shuffle(Dps).Take(2).ToArray();
        RandomLiquidHell = overrides.RandomLiquidHell ?? rng.NextObj(PerRole.All.Where(r => r != MainTank).ToArray());
        Twisters = Enumerable.Range(0, 3).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        LiquidHellOrders = Enumerable.Range(0, 5).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        DiagnosticLog.Info($"[UcobTwintania] Fireballs {FirstFireball}, {SecondFireball}; Hatches {FirstHatch}, {SecondHatch}, {string.Join("+", FirstHatchPair)}, {string.Join("+", SecondHatchPair)}; random Liquid Hell {RandomLiquidHell}.");
    }
}
