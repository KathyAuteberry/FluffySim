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
    public PartyRole? RavenDive { get; set; }
}

public sealed class UcobFellruinState
{
    // The three Neurolinks, as compass bearings.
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
        NaelBearing = overrides.NaelBearing ?? rng.NextObj(Links);
        var others = rng.Shuffle(Links.Where(l => l != NaelBearing)).ToArray();
        BahamutBearing = others[0];
        TwintaniaBearing = others[1];
        RavenFirst = overrides.RavenFirst ?? rng.NextBool();
        RavenDive = overrides.RavenDive ?? rng.NextObj(PerRole.All);
        Tethers = rng.Shuffle(PerRole.All.Where(r => r is not (MainTank or OffTank))).Take(2).ToArray();
        Meteors = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UcobFellruin] Nael {NaelBearing}, Bahamut {BahamutBearing}, Twintania {TwintaniaBearing}; {(RavenFirst ? "Raven Dive first" : "Dynamo first")} on {RavenDive}; tethers {string.Join(", ", Tethers)}.");
    }
}
