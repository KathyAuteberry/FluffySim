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
    // UNVERIFIED: where the four towers appear; seen from the middle, relative to Twintania.
    public IReadOnlyList<float> Towers { get; }
    public IReadOnlyList<PartyRole> Twisters { get; }

    // The dragons dive counter-clockwise from a Bahamut on a cardinal, clockwise from one on an intercardinal.
    public int DiveDirection => BahamutBearing % 90 == 0 ? -1 : 1;

    public UcobGrandOctetState(Rng rng, UcobGrandOctetStateOverrides overrides)
    {
        var bearings = Enumerable.Range(0, 8).Select(i => 45 * i);
        BahamutBearing = overrides.BahamutBearing ?? 45 * rng.Next(8);
        var rest = rng.Shuffle(bearings.Where(b => b != BahamutBearing)).ToArray();
        (NaelBearing, TwintaniaBearing) = (rest[0], rest[1]);
        var dragons = rng.Shuffle(new[] { UcobDragon.Firehorn, UcobDragon.Iceclaw, UcobDragon.Thunderwing, UcobDragon.TailOfDarkness, UcobDragon.FangOfLight });
        Dragons = rest[2..].OrderBy(b => (DiveDirection * (b - BahamutBearing) + 360) % 360).Select((b, i) => (dragons[i], b)).ToArray();
        Baits = Baited(rng.Shuffle(PerRole.All), overrides);
        var dps = rng.Shuffle(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps });
        Stack = [rng.NextObj(MainTank, OffTank), rng.NextObj(RegenHealer, ShieldHealer), dps[0], dps[1]];
        StackTarget = rng.NextObj(Stack.ToArray());
        var offset = rng.NextBool() ? 45f : 0f;
        Towers = Enumerable.Range(0, 4).Select(i => (TwintaniaBearing + offset + 90f * i) % 360f).ToArray();
        Twisters = rng.Shuffle(PerRole.All);
        DiagnosticLog.Info($"[UcobGrandOctet] Bahamut {BahamutBearing}, Nael {NaelBearing}, Twintania {TwintaniaBearing}; dragons {string.Join(", ", Dragons.Select(d => d.Bearing))}; baits {string.Join(", ", Baits)}; stack {string.Join(", ", Stack)}.");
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
