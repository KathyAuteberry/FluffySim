using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Twintania;

// What Twintania still does on the second Neurolink before the party pushes her off it.
public enum UcobSecondPush { BeforeTheHatch, BeforeTheTwister, AfterTheTwister }

public sealed class UcobTwintaniaStateOverrides
{
    public UcobSecondPush? SecondPush { get; set; }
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

    public UcobSecondPush SecondPush { get; }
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
        RandomLiquidHell = overrides.RandomLiquidHell ?? rng.NextObj(NonTanks);
        Twisters = Enumerable.Range(0, 3).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        LiquidHellOrders = Enumerable.Range(0, 5).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        SecondPush = overrides.SecondPush ?? rng.NextObj(System.Enum.GetValues<UcobSecondPush>());
        DiagnosticLog.Info($"[UcobTwintania] second push {SecondPush}; Fireballs {FirstFireball}, {SecondFireball}; Hatches {FirstHatch}, {SecondHatch}, {string.Join("+", FirstHatchPair)}, {string.Join("+", SecondHatchPair)}; random Liquid Hell {RandomLiquidHell}.");
    }

    // Maps the timeline of a party that pushes after the second Twister onto this run's.
    public float At(float time) => time < UcobTwintaniaScenario.SecondPushFrom ? time : time - SecondPush switch
    {
        UcobSecondPush.BeforeTheHatch => 9.0f,
        UcobSecondPush.BeforeTheTwister => 2.95f,
        _ => 0f,
    };

    // Who holds Twintania: the tanks swap after each Death Sentence.
    public PartyRole HolderAt(float time)
        => UcobTwintaniaScenario.DeathSentences.Count(d => time >= At(d) + 5f) % 2 == 0 ? MainTank : OffTank;
}
