using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Tenstrike.UcobTenstrikeScenario;

namespace AnoMech.Scenarios.UcobNative.Tenstrike;

public sealed class UcobTenstrikeAi : UcobTrioAi<UcobTenstrikeState>
{
    private static readonly PartyRole[] WestToEast =
        [PhysRangedDps, RegenHealer, MeleeDpsA, MainTank, OffTank, MeleeDpsB, ShieldHealer, CasterDps];

    private static readonly float[] LinkBearings = [300f, 180f, 60f];

    private static readonly Vector2[] WaitingSpots = [new(-18f, 1f), new(-12f, 12f), new(8f, 17f), new(15.5f, 10f), new(18f, 1f)];

    private static readonly int[] LinkTakers = [0, 1, 4];

    private const float ClearOfTheOrbs = 5f;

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
        Place(UcobTrio.VanishAt, r => LineUpSpot(r), reaction: BotReaction.Tight);
    }

    private static Vector2 LineUpSpot(PartyRole role) => new((Array.IndexOf(WestToEast, role) - 3.5f) * 3.4f, 2f);

    private Vector2 LinkOrWaitingSpot(PartyRole role) => Array.IndexOf(Targets, role) is var t and >= 0
        ? UcobNativeSpawn.Polar2(LinkBearings[t], 10f)
        : WaitingSpots[Array.IndexOf(Others, role)];

    private static Vector2? CornerAroundTheOrbs(Vector2 from, Vector2 to)
    {
        var path = to - from;
        var nearest = from + path * Math.Clamp(-Vector2.Dot(from, path) / path.LengthSquared(), 0f, 1f);
        return nearest.Length() < MathF.Min(ClearOfTheOrbs, from.Length() - 0.1f) ? Vector2.Normalize(nearest) * (ClearOfTheOrbs + 1f) : null;
    }

    private void TargetsIntoTheLinks()
    {
        const float leaveAt = FirstOrbsAt + 0.5f;
        Place(leaveAt, r => CornerAroundTheOrbs(LineUpSpot(r), LinkOrWaitingSpot(r)) ?? LinkOrWaitingSpot(r), reaction: BotReaction.Quick);
        foreach (var role in PerRole.All)
            if (CornerAroundTheOrbs(LineUpSpot(role), LinkOrWaitingSpot(role)) is { } corner)
                PlaceOne(leaveAt + 0.4f + Vector2.Distance(LineUpSpot(role), corner) / AiManager.RunSpeed, role, () => LinkOrWaitingSpot(role));
    }

    private void TargetsRunOutAndTakersStepIn()
    {
        Place(UcobTrio.CastAt + 14.4f, r => Array.IndexOf(Targets, r) is var t and >= 0 ? UcobNativeSpawn.Polar2(LinkBearings[t], 20f) : null);
        Place(UcobTrio.CastAt + 14.9f, r => Array.IndexOf(LinkTakers, Array.IndexOf(Others, r)) is var link and >= 0 ? UcobNativeSpawn.Polar2(LinkBearings[link], 10f) : null);
    }

    private static int Seat(IReadOnlyList<PartyRole> marked, PartyRole role)
        => Array.IndexOf(WestToEast.Where(marked.Contains).ToArray(), role);

    private void FirstEarthShakersOnTheMarkers() => Place(FirstIconsAt + 0.15f,
        r => Seat(State.FirstEarthShakers, r) is var s and >= 0 ? EarthShakerSpots[s] : SouthLink, sprint: true, reaction: BotReaction.Quick);

    private void SwapForTheSecondEarthShakers() => Place(FirstEarthShakersAt + 0.3f,
        r => Seat(State.SecondEarthShakers, r) is var s and >= 0 ? SecondEarthShakerSpots[s] : SouthLink, sprint: true, reaction: BotReaction.Quick);

    private void GatherAtTheSouthLink() => Place(SecondEarthShakersAt + 0.3f, _ => SouthLink, jitter: 0.5f, reaction: BotReaction.Quick);
}
