using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetStateOverrides
{
    public int? BahamutBearing { get; set; }
    public PartyRole? NaelBait { get; set; }
    public PartyRole? TwintaniaBait { get; set; }
}

public sealed class UcobGrandOctetState
{
    // UNVERIFIED: which Twintania slots can come up; she was 90 degrees from Bahamut in eight recordings and 135 in one.
    private static readonly int[] TwintaniaOffsets = [90, 135, 225, 270];

    public int BahamutBearing { get; }
    public int NaelBearing { get; }
    public int TwintaniaBearing { get; }
    // In the order they dive.
    public IReadOnlyList<(UcobDragon Dragon, int Bearing)> Dragons { get; }
    // Nael, the five dragons, Bahamut, Twintania.
    public IReadOnlyList<PartyRole> Baits { get; }
    public PartyRole NaelBait => Baits[0];
    public PartyRole BahamutBait => Baits[6];
    public PartyRole TwintaniaBait => Baits[7];
    public IReadOnlyList<PartyRole> Stack { get; }
    public PartyRole StackTarget { get; }
    public IReadOnlyList<int> Towers { get; }
    public IReadOnlyList<PartyRole> Twisters { get; }

    // The dragons dive counter-clockwise from a Bahamut on a cardinal, clockwise from one on an intercardinal.
    public int DiveDirection => BahamutBearing % 90 == 0 ? -1 : 1;

    public UcobGrandOctetState(Rng rng, UcobGrandOctetStateOverrides overrides)
    {
        var bearings = Enumerable.Range(0, 8).Select(i => 45 * i).ToArray();
        BahamutBearing = overrides.BahamutBearing ?? rng.NextObj(bearings);
        TwintaniaBearing = (BahamutBearing + rng.NextObj(TwintaniaOffsets)) % 360;
        NaelBearing = rng.NextObj(bearings.Where(b => b != BahamutBearing && b != TwintaniaBearing).ToArray());
        var dragons = rng.Shuffle(new[] { UcobDragon.Firehorn, UcobDragon.Iceclaw, UcobDragon.Thunderwing, UcobDragon.TailOfDarkness, UcobDragon.FangOfLight });
        Dragons = bearings.Where(b => b != BahamutBearing && b != NaelBearing && b != TwintaniaBearing)
            .OrderBy(b => (DiveDirection * (b - BahamutBearing) + 360) % 360).Select((b, i) => (dragons[i], b)).ToArray();
        Baits = Baited(rng.Shuffle(PerRole.All), overrides);
        var dps = rng.Shuffle(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps });
        Stack = [rng.NextObj(new[] { MainTank, OffTank }), rng.NextObj(new[] { RegenHealer, ShieldHealer }), dps[0], dps[1]];
        StackTarget = rng.NextObj(Stack.ToArray());
        Towers = rng.Shuffle(bearings).Take(4).ToArray();
        Twisters = rng.Shuffle(PerRole.All);
        DiagnosticLog.Info($"[UcobGrandOctet] Bahamut {BahamutBearing}, Nael {NaelBearing}, Twintania {TwintaniaBearing}; dragons {string.Join(", ", Dragons.Select(d => d.Bearing))}; baits {string.Join(", ", Baits)}; stack {string.Join(", ", Stack)}; towers {string.Join(", ", Towers)}.");
    }

    private static PartyRole[] Baited(IReadOnlyList<PartyRole> order, UcobGrandOctetStateOverrides overrides)
    {
        var baits = order.ToList();
        if (overrides.NaelBait is { } nael)
        {
            baits.Remove(nael);
            baits.Insert(0, nael);
        }
        if (overrides.TwintaniaBait is { } twintania && twintania != overrides.NaelBait)
        {
            baits.Remove(twintania);
            baits.Add(twintania);
        }
        return [.. baits];
    }
}
