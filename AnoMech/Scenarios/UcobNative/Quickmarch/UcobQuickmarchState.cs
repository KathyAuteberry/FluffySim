using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Quickmarch;

public sealed class UcobQuickmarchStateOverrides
{
    public int? Bearing { get; set; }
    public PartyRole? UnmarkedDps { get; set; }
}

public sealed class UcobQuickmarchState
{
    public static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // Where Bahamut stands between the other two, as a compass bearing.
    public int Bearing { get; }
    public bool NaelOnTheLeft { get; }
    public PartyRole UnmarkedDps { get; }
    public IReadOnlyList<PartyRole> Stack => Dps.Where(r => r != UnmarkedDps).ToArray();
    public PartyRole StackTarget { get; }
    public IReadOnlyList<PartyRole> Puddles { get; }
    public IReadOnlyList<PartyRole> Spreads { get; }
    public IReadOnlyList<PartyRole> Tethers { get; }
    public IReadOnlyList<PartyRole> Twisters { get; }
    public IReadOnlyList<PartyRole> EarthShakers => [RegenHealer, ShieldHealer, UnmarkedDps];

    public UcobQuickmarchState(Rng rng, UcobQuickmarchStateOverrides overrides)
    {
        Bearing = overrides.Bearing ?? 45 * rng.Next(8);
        NaelOnTheLeft = rng.NextBool();
        UnmarkedDps = overrides.UnmarkedDps ?? rng.NextObj(Dps);
        StackTarget = rng.NextObj(Stack.ToArray());
        Puddles = rng.Shuffle(PerRole.All).Take(4).ToArray();
        Spreads = rng.Shuffle(PerRole.All).Take(4).ToArray();
        Tethers = rng.Shuffle(PerRole.All.Where(r => r is not (MainTank or OffTank))).Take(2).ToArray();
        Twisters = rng.Shuffle(PerRole.All);
        DiagnosticLog.Info($"[UcobQuickmarch] bosses at {Bearing}; unmarked {UnmarkedDps}; tethers {string.Join(", ", Tethers)}.");
    }
}
