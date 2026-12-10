using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Fellruin;

public sealed class UcobFellruinStateOverrides
{
    public bool? RavenFirst { get; set; }
    public int? NaelBearing { get; set; }
    public int? TwintaniaBearing { get; set; }
    public PartyRole? RavenDive { get; set; }
}

public sealed class UcobFellruinState
{
    public static readonly int[] Links = [60, 180, 300];

    public int NaelBearing { get; }
    public int BahamutBearing { get; }
    public int TwintaniaBearing { get; }
    public bool RavenFirst { get; }
    public PartyRole RavenDive { get; }
    public IReadOnlyList<PartyRole> Tethers { get; }
    public IReadOnlyList<PartyRole> Meteors { get; }

    public UcobFellruinState(Rng rng, UcobFellruinStateOverrides overrides)
    {
        var spots = rng.Shuffle(Links).ToList();
        NaelBearing = TakeOr(spots, overrides.NaelBearing);
        TwintaniaBearing = TakeOr(spots, overrides.TwintaniaBearing is { } twintania && twintania != NaelBearing ? twintania : null);
        BahamutBearing = spots[0];
        RavenFirst = overrides.RavenFirst ?? rng.NextBool();
        RavenDive = overrides.RavenDive ?? rng.NextObj(PerRole.All);
        Tethers = rng.Shuffle(PerRole.All).Take(2).ToArray();
        Meteors = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UcobFellruin] Nael {NaelBearing}, Bahamut {BahamutBearing}, Twintania {TwintaniaBearing}; {(RavenFirst ? "Raven Dive first" : "Dynamo first")} on {RavenDive}; tethers {string.Join(", ", Tethers)}.");
    }

    private static int TakeOr(List<int> spots, int? wanted)
    {
        var spot = wanted is { } w && spots.Contains(w) ? w : spots[0];
        spots.Remove(spot);
        return spot;
    }
}
