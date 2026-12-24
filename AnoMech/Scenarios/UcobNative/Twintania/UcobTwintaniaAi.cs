using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Twintania.UcobTwintaniaScenario;

namespace AnoMech.Scenarios.UcobNative.Twintania;

public sealed class UcobTwintaniaAi : IScenarioAi<UcobTwintaniaState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private const float LinkRadiusOutside = 3.4f;
    private const float ReactsAfterSnapshot = 0.1f;

    private static readonly Vector2 FirstStack = new(-11.4f, -0.4f);
    private static readonly Vector2 SecondStack = new(0f, 1f);
    private static readonly Vector2 NorthWestLink = new(-7.9f, -3.96f);
    private static readonly Vector2 NorthEastLink = new(7.22f, -4.32f);

    private static readonly Dictionary<PartyRole, Vector2> FirstSpots = new()
    {
        [RegenHealer] = new(-16f, -5f), [ShieldHealer] = new(-18f, 0f), [MeleeDpsA] = new(-13f, 5f),
        [MeleeDpsB] = new(-9f, 5f), [PhysRangedDps] = new(0f, 10f), [CasterDps] = new(-16.5f, 4f),
    };

    private static readonly Dictionary<PartyRole, Vector2> SecondSpots = new()
    {
        [RegenHealer] = new(1.5f, 3.5f), [ShieldHealer] = new(7f, 5f), [MeleeDpsA] = new(4f, -0.5f),
        [MeleeDpsB] = new(8.5f, 1f), [PhysRangedDps] = new(0f, 9f), [CasterDps] = new(11f, 4.5f),
    };

    private static readonly Dictionary<PartyRole, Vector2> ThirdSpots = new()
    {
        [RegenHealer] = new(9.5f, 6f), [ShieldHealer] = new(-9.5f, 6f), [MeleeDpsA] = new(5f, 6f),
        [MeleeDpsB] = new(-5f, 6f), [PhysRangedDps] = new(-15f, 5f), [CasterDps] = new(-7.5f, 10f),
    };

    private static readonly Vector2[] NorthWestToWest = [new(-14.5f, -14f), new(-17f, -10f), new(-18.5f, -6f), new(-19f, -2.5f), new(-19f, 0.5f)];
    private static readonly Vector2[] WestToSouth = [new(-17f, 9f), new(-14f, 13f), new(-10f, 16f), new(-6f, 18f), new(-2f, 19f)];
    private static readonly Vector2[] WestToNorthEarly = [new(-18.5f, -3f), new(-17f, -9f), new(-12f, -14f), new(-5.5f, -17.5f), new(1f, -18.5f)];
    private static readonly Vector2[] NorthToEast = [new(0f, -18.5f), new(7f, -17f), new(13f, -13f), new(17f, -7f), new(18.5f, -2f)];

    private AiManager ai = null!;
    private SimWorld world = null!;
    private UcobTwintaniaState state = null!;

    public void Run(UcobTwintaniaState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);
        SpreadBehindTwintaniaOnTheNorthWestLink();
        DodgeTwistersIntoTheFirstFireballStack();
        FollowTwintaniaToTheNorthEastLink();
        BaitLiquidHells(BaitedLiquidHells[0], NorthWestToWest, new(-16.5f, 9f), PhysRangedDps);
        TakeTheFirstHatchInTheNorthWestLink();
        BaitLiquidHells(BaitedLiquidHells[1], WestToSouth, new(6.5f, 15f), state.FirstHatch == PhysRangedDps ? CasterDps : PhysRangedDps);
        SwapTanks(DeathSentences[1], SecondFront, SecondSide);
        GatherAgainBesideTheNorthEastLink();
        BaitTheSecondTwistersBeforeTheHatch();
        FollowTwintaniaToTheSouthLink();
        BaitLiquidHells(BaitedLiquidHells[2], WestToNorthEarly, new(8f, -14f), PhysRangedDps);
        TakeThePairOfHatches(FirstPairSpawns, state.FirstHatchPair);
        StackNorthOfTwintaniaWhileOneRunsLiquidHell();
        SwapTanks(DeathSentences[2], ThirdFront, ThirdSide);
        BaitTheThirdTwistersBeforeThePairOfHatches();
        BaitLiquidHells(BaitedLiquidHells[3], NorthToEast, new(13f, 4f), PhysRangedDps, walksStraightThere: state.SecondHatchPair.Contains(PhysRangedDps));
        WalkAroundTheTwistersToTheNorth();
    }

    private static readonly Vector2 FirstFront = new(-4.4f, -7.5f);
    private static readonly Vector2 FirstSide = new(-4f, 0.5f);
    private static readonly Vector2 SecondFront = new(10.5f, -8.5f);
    private static readonly Vector2 SecondSide = new(12.5f, 0f);
    private static readonly Vector2 ThirdFront = new(0f, 13.5f);
    private static readonly Vector2 ThirdSide = new(7.5f, 10f);

    private const float HoldDistance = 4.9f;
    private static readonly Vector2 SouthLink = new(South.X, South.Z);

    private static Vector2 LinkOf(Vector2 front)
        => new[] { NorthWestLink, NorthEastLink, SouthLink }.MinBy(link => Vector2.Distance(link, front));

    private static Vector2 Holding(Vector2 towards)
    {
        var link = LinkOf(towards);
        return link + HoldDistance * Vector2.Normalize(towards - link);
    }

    private static Vector2 HoldingButStepped(Vector2 front, Vector2 step)
    {
        var link = LinkOf(front);
        var outwards = Vector2.Normalize(front - link);
        var along = new Vector2(-outwards.Y, outwards.X);
        var angle = step.Length() / HoldDistance * (Vector2.Dot(step, along) < 0f ? -1f : 1f);
        var turned = new Vector2(outwards.X * MathF.Cos(angle) - outwards.Y * MathF.Sin(angle), outwards.X * MathF.Sin(angle) + outwards.Y * MathF.Cos(angle));
        return link + HoldDistance * turned;
    }

    private PartyRole HolderAt(float at) => state.HolderAt(state.At(at));

    private (PartyRole, Vector2)[] Tanks(float at, Vector2 front, Vector2 side)
        => HolderAt(at) == MainTank ? [(MainTank, Holding(front)), (OffTank, side)] : [(OffTank, Holding(front)), (MainTank, side)];

    private void PullTwintania(float at, Vector2 from, Vector2 to, Vector2 front)
    {
        Place(at, [(HolderAt(at), TankDrag.Pull(from, to, HoldDistance))], jitter: 0f, reaction: BotReaction.None);
        Place(at + Vector2.Distance(from, to) / FollowSpeed + 1.5f, [(HolderAt(at), Holding(front))], jitter: 0f, reaction: BotReaction.None);
    }

    private void Place(float at, IEnumerable<(PartyRole, Vector2)> spots, float? arrival = null, float jitter = 0.2f, BotReaction? reaction = null, bool sprint = false)
        => ai.Move(state.At(at), () => AiMove.ByRole(spots.ToArray()), jitter: jitter, arrivalTime: arrival is { } a ? state.At(a) : null, reaction: reaction, sprint: sprint);

    private static IEnumerable<(PartyRole, Vector2)> All(Dictionary<PartyRole, Vector2> spots, params PartyRole[] but)
        => spots.Where(s => !but.Contains(s.Key)).Select(s => (s.Key, s.Value));

    private static IEnumerable<(PartyRole, Vector2)> Shifted(IEnumerable<(PartyRole Role, Vector2 Spot)> spots, Vector2 by)
        => spots.Select(s => (s.Role, s.Spot + by));

    private static float Dodge(int twister) => TwisterCasts[twister] + TwisterHitsAfter + UcobHazards.TwisterSnapshotAfterHit + ReactsAfterSnapshot;

    private void SpreadBehindTwintaniaOnTheNorthWestLink() => Place(0f, [.. All(FirstSpots), .. Tanks(0f, FirstFront, FirstSide)], jitter: 0f, reaction: BotReaction.None);

    private void DodgeTwistersIntoTheFirstFireballStack()
    {
        var keepsOut = state.FirstFireball == PhysRangedDps ? CasterDps : PhysRangedDps;
        Place(Dodge(0),
        [
            .. UcobTwintaniaState.NonTanks.Where(r => r != keepsOut).Select(r => (r, FirstStack)),
            (keepsOut, FirstSpots[keepsOut] + (keepsOut == CasterDps ? new Vector2(1f, 5f) : new Vector2(3f, 2f))),
            (MainTank, HoldingButStepped(FirstFront, new Vector2(2.5f, -1f))), (OffTank, FirstSide + new Vector2(3f, 1f)),
        ], jitter: 0.3f, reaction: BotReaction.Quick);
        SwapTanks(DeathSentences[0], FirstFront, FirstSide);
    }

    private void SwapTanks(float deathSentenceAt, Vector2 front, Vector2 side)
        => Place(deathSentenceAt + 4.4f, Tanks(deathSentenceAt + 5f, front, side), reaction: BotReaction.Tight);

    private void FollowTwintaniaToTheNorthEastLink()
    {
        PullTwintania(FirstMove, NorthWestLink, NorthEastLink, SecondFront);
        Place(FirstMove + 0.5f, [.. All(SecondSpots, PhysRangedDps), .. Tanks(FirstMove, SecondFront, SecondSide).Where(t => t.Item1 != HolderAt(FirstMove))]);
    }

    private void BaitLiquidHells(float at, Vector2[] route, Vector2 exit, PartyRole baiter, bool walksStraightThere = true)
    {
        if (walksStraightThere) Place(at - 5f, [(baiter, route[0])], arrival: at - 0.3f, jitter: 0f);
        for (var i = 1; i < route.Length; i++) Place(at + (i - 1) * LiquidHellEvery + 0.1f, [(baiter, route[i])], jitter: 0f, reaction: BotReaction.None);
        Place(at + (route.Length - 1) * LiquidHellEvery + 0.1f, [(baiter, exit)], jitter: 0f, reaction: BotReaction.Tight);
    }

    private void TakeTheFirstHatchInTheNorthWestLink()
    {
        Place(FirstHatchSpawns + 0.6f, [(state.FirstHatch, NorthWestLink)], jitter: 0f);
        Place(FirstHatchSpawns + 9f, [(state.FirstHatch, state.FirstHatch == PhysRangedDps ? new Vector2(-1f, 8f) : SecondSpots[state.FirstHatch])]);
    }

    private void GatherAgainBesideTheNorthEastLink() => Place(61.5f, All(SecondSpots));

    private static Vector2 JustOutside(Vector2 link, Vector3 boss)
    {
        var away = Vector2.Normalize(link - new Vector2(boss.X, boss.Z));
        return link + away * LinkRadiusOutside;
    }

    private void BaitTheSecondTwistersBeforeTheHatch()
    {
        var target = state.SecondHatch;
        if (state.SecondPush == UcobSecondPush.BeforeTheHatch) return;
        if (state.SecondPush == UcobSecondPush.BeforeTheTwister)
        {
            Place(SecondHatchSpawns + 0.6f, [(target, NorthWestLink)], jitter: 0f);
            return;
        }
        Place(SecondHatchSpawns + 0.6f, [(target, JustOutside(NorthWestLink, NorthEast))], jitter: 0f);
        Place(Dodge(1), [(target, NorthWestLink),
            .. Shifted([.. All(SecondSpots, target), .. Tanks(TwisterCasts[1], SecondFront, SecondSide).Where(t => t.Item1 != state.HolderAt(state.At(TwisterCasts[1])))],
                new Vector2(0f, 2.6f)),
            (state.HolderAt(state.At(TwisterCasts[1])), HoldingButStepped(SecondFront, new Vector2(2.6f, 0f)))], jitter: 0f, reaction: BotReaction.Quick);
    }

    private void FollowTwintaniaToTheSouthLink()
    {
        PullTwintania(state.SecondPush == UcobSecondPush.AfterTheTwister ? SecondMove + 3.2f : SecondMove, NorthEastLink, SouthLink, ThirdFront);
        Place(SecondMove + 3.2f, [.. All(ThirdSpots, PhysRangedDps), .. Tanks(SecondMove, ThirdFront, ThirdSide).Where(t => t.Item1 != HolderAt(SecondMove))]);
    }

    private static (PartyRole Left, PartyRole Right) LeftAndRight(IReadOnlyList<PartyRole> pair)
    {
        bool onTheLeft(PartyRole r) => ThirdSpots[r].X < 0f;
        var first = pair[0];
        var second = pair[1];
        return onTheLeft(first) == onTheLeft(second)
            ? (ThirdSpots[first].X <= ThirdSpots[second].X ? (first, second) : (second, first))
            : onTheLeft(first) ? (first, second) : (second, first);
    }

    private void TakeThePairOfHatches(float spawnsAt, IReadOnlyList<PartyRole> pair)
    {
        var (left, right) = LeftAndRight(pair);
        var (leftVia, rightVia) = (new Vector2(-13f, 1f), new Vector2(13f, 1f));
        Place(spawnsAt + 0.5f, [(left, leftVia), (right, rightVia)], jitter: 0f);
        Place(spawnsAt + 3.6f, [(left, NorthWestLink), (right, NorthEastLink)], jitter: 0f, reaction: BotReaction.Tight);
    }

    private static Vector2[] LiquidHellRoute(Vector2 from)
    {
        var side = from.X < 0f ? -1f : 1f;
        Vector2[] east = from.Y > 0f
            ? [new(15f, 13.5f), new(18.5f, 5f), new(17.5f, -3f), new(12f, -8f), new(6.5f, -1.5f)]
            : [new(14f, -11f), new(19f, -4f), new(17.5f, 4f), new(12f, 2f), new(6.5f, 9f)];
        return east.Select(p => p with { X = p.X * side }).ToArray();
    }

    private void StackNorthOfTwintaniaWhileOneRunsLiquidHell()
    {
        var runner = state.RandomLiquidHell;
        Vector2[] route = [];
        var hatched = state.FirstHatchPair.Contains(runner);
        world.Events.Add(state.At(RandomLiquidHellAt) + 0.1f, () =>
        {
            if (world.Party.Get(runner) is { } m) route = LiquidHellRoute(new Vector2(m.Position.X, m.Position.Z));
        });
        Run(0, RandomLiquidHellAt + (hatched ? 1.0f : 0.15f));
        Run(1, RandomLiquidHellAt + LiquidHellEvery + (hatched ? 0.9f : 0.5f));
        Run(2, RandomLiquidHellAt + 2 * LiquidHellEvery + 0.5f);
        Run(3, RandomLiquidHellAt + 3 * LiquidHellEvery + 0.4f);
        var stacking = PerRole.All.Where(r => r != state.HolderAt(state.At(RandomLiquidHellAt)) && r != runner).ToArray();
        Place(RandomLiquidHellAt + 0.8f, stacking.Where(r => !state.FirstHatchPair.Contains(r)).Select(r => (r, SecondStack)), reaction: BotReaction.Quick, sprint: true);
        Place(RandomLiquidHellAt + 1.4f, stacking.Where(state.FirstHatchPair.Contains).Select(r => (r, SecondStack)), reaction: BotReaction.Prepared);
        ai.Move(state.At(RandomLiquidHellAt) + 4 * LiquidHellEvery + 0.15f, () => AiMove.ByRole(route.Length > 4
            ? [(runner, runner == state.SecondFireball ? SecondStack : route[4])] : []), jitter: 0f, reaction: BotReaction.None);
        Place(SecondFireballHits + 11.0f, All(ThirdSpots));

        void Run(int leg, float at) => ai.Move(state.At(at), () => AiMove.ByRole(route.Length > leg ? [(runner, route[leg])] : []), jitter: 0f,
            sprint: leg == 0, reaction: leg == 0 ? BotReaction.Quick : BotReaction.None);
    }

    private void WalkAroundTheTwistersToTheNorth()
    {
        if (state.SecondHatchPair.Contains(PhysRangedDps)) return;
        Place(BaitedLiquidHells[3] - 4.95f, [(PhysRangedDps, new(-16f, -11f))], jitter: 0f, reaction: BotReaction.Prepared);
        Place(BaitedLiquidHells[3] - 3.0f, [(PhysRangedDps, NorthToEast[0])], jitter: 0f);
    }

    private void BaitTheThirdTwistersBeforeThePairOfHatches()
    {
        var (left, right) = LeftAndRight(state.SecondHatchPair);
        Place(SecondPairSpawns + 0.5f, [(left, JustOutside(NorthWestLink, South)), (right, JustOutside(NorthEastLink, South))], jitter: 0f);
        Place(Dodge(2), [(left, NorthWestLink), (right, NorthEastLink),
            .. Shifted([.. All(ThirdSpots, left, right), .. Tanks(TwisterCasts[2], ThirdFront, ThirdSide).Where(t => t.Item1 != HolderAt(TwisterCasts[2]))], new Vector2(0f, 2.6f)),
            (HolderAt(TwisterCasts[2]), HoldingButStepped(ThirdFront, new Vector2(2.6f, 0f)))], jitter: 0f, reaction: BotReaction.Quick);
        if (left != PhysRangedDps && right != PhysRangedDps)
            Place(Dodge(2), [(PhysRangedDps, ThirdSpots[PhysRangedDps] - new Vector2(2.5f, 1.3f))], jitter: 0f);
        Place(SecondPairSpawns + 12.7f, [.. All(ThirdSpots, PhysRangedDps), .. Tanks(TwisterCasts[2], ThirdFront, ThirdSide)]);
    }
}
