using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative.Adds;

public sealed class UcobAddsStateOverrides
{
    public ushort? FirstLine { get; set; }
    public ushort? SecondLine { get; set; }
    public PartyRole? FirstUnmarked { get; set; }
    public PartyRole? SecondUnmarked { get; set; }
}

public sealed class UcobAddsState
{
    public const int Rotations = 2;

    public static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    public static readonly ushort[] Lines =
    [
        NpcYellId.ChariotThenBeamThenRaven, NpcYellId.ChariotThenRavenThenBeam,
        NpcYellId.DynamoThenRavenThenBeam, NpcYellId.DynamoThenChariotThenRaven,
    ];

    // Per rotation: the second always opens with the other one of Dynamo and Chariot.
    public IReadOnlyList<ushort> LineYells { get; }
    // The DPS Twintania leaves out of each set of Hatches.
    public IReadOnlyList<PartyRole> Unmarked { get; }
    public IReadOnlyList<PartyRole> RavenDives { get; }
    public IReadOnlyList<PartyRole> Beams { get; }
    // The first four living players of each order get the Twisters, two sets per rotation.
    public IReadOnlyList<IReadOnlyList<PartyRole>> Twisters { get; }
    // One order per puddle of each set: the first who is far enough out gets it.
    public IReadOnlyList<IReadOnlyList<PartyRole>> LiquidHellOrders { get; }

    public UcobAddsState(Rng rng, UcobAddsStateOverrides overrides)
    {
        var first = overrides.FirstLine ?? (overrides.SecondLine is { } s ? rng.NextObj(OpeningOtherThan(s)) : rng.NextObj(Lines));
        var second = overrides.SecondLine is { } chosen && OpensWithDynamo(chosen) != OpensWithDynamo(first) ? chosen : rng.NextObj(OpeningOtherThan(first));
        LineYells = [first, second];
        Unmarked = [overrides.FirstUnmarked ?? rng.NextObj(Dps), overrides.SecondUnmarked ?? rng.NextObj(Dps)];
        RavenDives = [rng.NextObj(PerRole.All), rng.NextObj(PerRole.All)];
        Beams = [rng.NextObj(PerRole.All), rng.NextObj(PerRole.All)];
        Twisters = Enumerable.Range(0, 2 * Rotations).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        LiquidHellOrders = Enumerable.Range(0, 5 * Rotations).Select(_ => rng.Shuffle(PerRole.All)).ToArray();
        DiagnosticLog.Info($"[UcobAdds] lines {first}, {second}; unmarked {string.Join(", ", Unmarked)}; Raven Dives {string.Join(", ", RavenDives)}; Beams {string.Join(", ", Beams)}.");
    }

    public static bool OpensWithDynamo(ushort yell) => UcobNaelQuotes.All[yell].Keywords[0].Mechanic == UcobNaelQuotes.Dynamo;

    private static ushort[] OpeningOtherThan(ushort yell) => Lines.Where(l => OpensWithDynamo(l) != OpensWithDynamo(yell)).ToArray();

    public IReadOnlyList<UcobNaelQuotes.Mechanic> Line(int rotation) => UcobNaelQuotes.All[LineYells[rotation]].Keywords.Select(k => k.Mechanic).ToArray();

    public IReadOnlyList<PartyRole> Hatches(int rotation) => Dps.Where(r => r != Unmarked[rotation]).ToArray();

    // Base Neurolinks: D1 north-west, D2 north-east, D3 south; D4 takes over the unmarked one's.
    public PartyRole InLink(int rotation, int link)
    {
        var owner = Dps[link];
        return owner == Unmarked[rotation] ? CasterDps : owner;
    }
}
