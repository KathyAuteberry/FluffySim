using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Tenstrike.UcobTenstrikeScenario;

namespace AnoMech.Scenarios.UcobNative.Tenstrike;

public sealed class UcobTenstrikeAi : UcobTrioAi<UcobTenstrikeState>
{
    private static readonly PartyRole[] WestToEast =
        [PhysRangedDps, RegenHealer, MeleeDpsA, MainTank, OffTank, MeleeDpsB, ShieldHealer, CasterDps];

    private static readonly float[] LinkBearings = [300f, 180f, 60f];

    private static readonly Vector2[] WaitingSpots = [new(-18f, 1f), new(-12f, 12f), new(18f, 1f), new(8f, 17f), new(15.5f, 10f)];

    private static readonly Vector2[] EarthShakerSpots = [new(-19.3f, 5f), new(-11.5f, -16.4f), new(11.5f, -16.4f), new(19.3f, 5f)];

    private static readonly Vector2[] SecondEarthShakerSpots = [new(-12.5f, 2.5f), new(-7f, -11f), new(7f, -11f), new(12.5f, 2.5f)];

    private static readonly Vector2 SouthLink = new(0f, 8.75f);

    protected override void Play()
    {
        LineUpWestToEast();
        TargetsIntoTheLinks();
        TargetsRunOutAndTakersStepIn();
        FirstEarthShakersOnTheMarkers();
        SwapForTheSecondEarthShakers();
        GatherAtTheSouthLink();
    }

    private PartyRole[] Targets => WestToEast.Where(State.Hatches.Contains).ToArray();

    private PartyRole[] Others => WestToEast.Where(r => !State.Hatches.Contains(r)).ToArray();

    private void LineUpWestToEast()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 5f), jitter: 1.5f);
        Place(UcobTrio.VanishAt, r => new((Array.IndexOf(WestToEast, r) - 3.5f) * 3.4f, 0f));
    }

    private void TargetsIntoTheLinks() => Place(FirstOrbsAt + 0.5f, r => Array.IndexOf(Targets, r) is var t and >= 0
        ? UcobNativeSpawn.Polar2(LinkBearings[t], 10f)
        : WaitingSpots[Array.IndexOf(Others, r)]);

    private void TargetsRunOutAndTakersStepIn()
    {
        Place(UcobTrio.CastAt + 14.4f, r => Array.IndexOf(Targets, r) is var t and >= 0 ? UcobNativeSpawn.Polar2(LinkBearings[t], 20f) : null);
        Place(UcobTrio.CastAt + 14.9f, r => Array.IndexOf(Others, r) is var o and >= 0 and < 3 ? UcobNativeSpawn.Polar2(LinkBearings[o], 10f) : null);
    }

    private static int Seat(IReadOnlyList<PartyRole> marked, PartyRole role)
        => Array.IndexOf(WestToEast.Where(marked.Contains).ToArray(), role);

    private void FirstEarthShakersOnTheMarkers() => Place(FirstIconsAt + 0.4f,
        r => Seat(State.FirstEarthShakers, r) is var s and >= 0 ? EarthShakerSpots[s] : SouthLink, sprint: true);

    private void SwapForTheSecondEarthShakers() => Place(FirstEarthShakersAt + 0.3f,
        r => Seat(State.SecondEarthShakers, r) is var s and >= 0 ? SecondEarthShakerSpots[s] : SouthLink);

    private void GatherAtTheSouthLink() => Place(SecondEarthShakersAt + 0.3f, _ => SouthLink, jitter: 0.5f);
}
