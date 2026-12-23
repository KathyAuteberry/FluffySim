using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.TeaNative.PerfectAlexander;

public sealed class TeaPerfectAlexanderElementalAi : TeaPerfectAlexanderPartyAi
{
    public override string Name => "Elemental – Tuufless";
    public override string Group => "Elemental";

    protected override IReadOnlyList<PartyRole> PrisonOrder { get; } =
        [ShieldHealer, RegenHealer, OffTank, MainTank, PhysRangedDps, CasterDps, MeleeDpsB];

    private static readonly PartyRole[] WestStayingPriority = [RegenHealer, PhysRangedDps, MeleeDpsA, MainTank];
    private static readonly PartyRole[] EastStayingPriority = [ShieldHealer, CasterDps, MeleeDpsB, OffTank];

    private static readonly Vector2 SouthWestTile = new(-8f, 8f);
    private static readonly Vector2[] TilesInWalkingOrder = [SouthWestTile, SouthTile, SouthEastTile, EastTile];

    protected override Vector2 SpreadSpot(PartyRole role) => role switch
    {
        PhysRangedDps => new(-11f, -11f),
        MainTank => new(0f, -11f),
        CasterDps => new(11f, -11f),
        RegenHealer => new(-11f, 0f),
        ShieldHealer => new(11f, 0f),
        MeleeDpsA => new(-11f, 11f),
        OffTank => new(0f, 11f),
        _ => new(11f, 11f),
    };

    protected override Vector2 StackSpot(PartyRole role)
        => new Vector2(StacksWest(role, state.OpticalStackTargets) ? -7f : 7f, 0f) + RingOffset(role, 0.8f);

    internal static bool StacksWest(PartyRole role, IReadOnlyList<PartyRole> marked)
    {
        var west = WestStayingPriority.Contains(role);
        var side = west ? WestStayingPriority : EastStayingPriority;
        var switches = marked.All(side.Contains) && role == marked.MaxBy(r => Array.IndexOf(side, r));
        return west != switches;
    }

    protected override Vector2 ForTheBetaStacks(BetaRole role) => role switch
    {
        BetaRole.LightBeacon => new(0f, -5.6f),
        BetaRole.LightFar => new(-1f, -4.8f),
        BetaRole.LightNear => new(1f, -4.8f),
        BetaRole.LightShared => new(0f, -4.0f),
        BetaRole.DarkBeacon => new(0.8f, 7.6f),
        BetaRole.DarkUntethered => new(-0.8f, 7.6f),
        BetaRole.DarkFar => new(0f, 8.4f),
        _ => new(0f, 6.6f),
    };

    protected override Vector2 JudgmentStart(int firstSet, int lastSet) => NeighbouringTiles(firstSet, lastSet).Start;
    protected override Vector2 JudgmentEnd(int firstSet, int lastSet) => NeighbouringTiles(firstSet, lastSet).End;

    internal static (Vector2 Start, Vector2 End) NeighbouringTiles(int firstSet, int lastSet)
        => TilesInWalkingOrder.SelectMany(_ => TilesInWalkingOrder, (start, end) => (Start: start, End: end))
            .First(pair => SetOf(pair.Start) == lastSet && SetOf(pair.End) == firstSet
                && Math.Abs(Array.IndexOf(TilesInWalkingOrder, pair.Start) - Array.IndexOf(TilesInWalkingOrder, pair.End)) == 1);

    private static int SetOf(Vector2 tile) => tile == SouthTile ? 2 : tile == SouthEastTile ? 1 : 0;
}
