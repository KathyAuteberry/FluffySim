using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Blackfire;

public sealed class UcobBlackfireStateOverrides
{
    public int? NaelBearing { get; set; }
    public PartyRole? Dive { get; set; }
    public bool? MainTankMarked { get; set; }
}

public sealed class UcobBlackfireState
{
    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    public int NaelBearing { get; }
    // The triangle only turns: Nael is always clockwise from Bahamut and counter-clockwise from Twintania.
    public int BahamutBearing => (NaelBearing + 225) % 360;
    public int TwintaniaBearing => (NaelBearing + 90) % 360;
    public PartyRole Dive { get; }
    public PartyRole LiquidHell { get; }
    public PartyRole Beam { get; }
    public IReadOnlyList<PartyRole> Marked { get; }
    public PartyRole StackTarget { get; }
    public IReadOnlyList<PartyRole> Hypernovas { get; }

    public UcobBlackfireState(Rng rng, UcobBlackfireStateOverrides overrides)
    {
        NaelBearing = overrides.NaelBearing ?? 45 * rng.Next(8);
        Dive = overrides.Dive ?? rng.NextObj(PerRole.All);
        LiquidHell = rng.NextObj(PerRole.All);
        Beam = rng.NextObj(PerRole.All);
        var tank = (overrides.MainTankMarked ?? rng.NextBool()) ? MainTank : OffTank;
        Marked = [tank, rng.NextObj(RegenHealer, ShieldHealer), .. rng.Shuffle(Dps).Take(2)];
        StackTarget = rng.NextObj(Marked.ToArray());
        Hypernovas = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UcobBlackfire] Nael at {NaelBearing}; dive on {Dive}; Liquid Hell {LiquidHell}; stack {string.Join(", ", Marked)}; Hypernovas {string.Join(", ", Hypernovas)}.");
    }
}
