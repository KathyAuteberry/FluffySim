using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.WakingTitan.UwuWakingTitanScenario;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.WakingTitan;

public sealed class UwuWakingTitanAi : IScenarioAi<UwuWakingTitanState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public static readonly Vector2[] GaolWaymarks = [new(0f, -6.7f), new(0f, 0f), new(0f, 6.7f)];
    private static readonly Vector2 NorthStack = new(0f, -8f);
    private static readonly Vector2 TankSpot = new(0f, 6.5f);
    private static readonly Sign[] GaolMarkers = [Sign.Attack1, Sign.Attack2, Sign.Attack3];
    private static readonly Vector2[] BesideTheFirstLandslide = [new(4.1f, -4.4f), new(4.3f, 0f), new(4.3f, 6.5f)];
    private static readonly float[] LandslideOffsets = UwuConstants.Geometry.TitanLandslideOffsets.ToArray();
    private const float ExplosionClearance = 7.5f;
    private const float DodgeReach = 9f;
    private const float SludgeClearance = 6.2f;

    private AiManager ai = null!;
    private UwuWakingTitanState state = null!;

    public void Run(UwuWakingTitanState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        TankSouthPartyNorth();
        StackThenSplitForWeightsOfTheLand();
        RunOppositeTheJump();
        StandBesideTitanForTheKnockback();
        MarkTheGaolsFromTitanOutwards();
        WalkOutOfTheHoleBeforeTheLastBoulder();
        GaolsStepOntoTheWaymarksAfterTheFirstLandslide();
        MainTankAimsTheSecondLandslide();
        FreedPrisonersLeaveTheSludge();
        RegroupAfterTheChain();
        DodgeTheLandslidesWhereverTitanFaces(world);
    }

    private UwuTitanFrame Frame => state.Frame;
    private IEnumerable<PartyRole> NotGaoled => PerRole.All.Where(r => r != MainTank && !state.GaolTargets.Contains(r));
    private Vector2 PartySpot => Frame.World2(9f, -12.5f);

    private void TankSouthPartyNorth() => ai.Move(0f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, r == MainTank ? TankSpot : NorthStack)).ToArray()), arrivalTime: MountainBusterAt - 0.5f);

    private void StackThenSplitForWeightsOfTheLand()
    {
        var stack = PerRole.All.Where(r => r != MainTank).ToArray();
        ai.Move(WeightOfTheLandAt[0] + 0.05f, () => AiMove.ByRole(
            stack.Select((r, i) => (r, NorthStack + new Vector2(i % 2 == 0 ? -7f : 7f, 0f))).Append((MainTank, new Vector2(6.5f, 6f))).ToArray()),
            jitter: 0.2f, reaction: BotReaction.Prepared);
        ai.Move(WeightOfTheLandAt[1] + 0.05f, () => AiMove.ByRole(
            stack.Select(r => (r, NorthStack)).Append((MainTank, TankSpot)).ToArray()), jitter: 0.2f, reaction: BotReaction.Prepared);
    }

    private void RunOppositeTheJump() => ai.Move(JumpAt - 0.4f, () => AiMove.All(Frame.World2(0f, 10f)), sprint: true, reaction: BotReaction.Tight);

    private void StandBesideTitanForTheKnockback() => ai.Move(JumpLandsAt + 0.2f, () => AiMove.All(Frame.World2(0.57f, -9.33f)),
        jitter: 0.1f, arrivalTime: UpheavalHitAt - 1f);

    private void MarkTheGaolsFromTitanOutwards() => ai.Automarker(RockThrowAt + 0.1f,
        () => state.GaolTargets.Select((role, i) => (role, i)).ToDictionary(g => g.role, g => GaolMarkers[g.i]));

    private void WalkOutOfTheHoleBeforeTheLastBoulder()
    {
        ai.Move(BoulderBurstHitAt + 0.05f, () => AiMove.ByRole(
            NotGaoled.Select(r => (r, PartySpot))
                .Append((MainTank, Frame.World2(-0.5f, 15f)))
                .Concat(state.GaolTargets.Select((r, i) => (r, Frame.World2(BesideTheFirstLandslide[i].X, BesideTheFirstLandslide[i].Y)))).ToArray()),
            jitter: 0.1f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(LandslideAt[0] + 0.06f, () => AiMove.ByRole((MainTank, Frame.World2(-4.5f, 14.5f))), jitter: 0f, reaction: BotReaction.Prepared);
    }

    private void GaolsStepOntoTheWaymarksAfterTheFirstLandslide() => ai.Move(LandslideAt[0] + LandslideResolves + 0.07f, () => AiMove.ByRole(
        state.GaolTargets.Select((r, i) => (r, Frame.World2(GaolWaymarks[i].X, GaolWaymarks[i].Y))).ToArray()), jitter: 0f, sprint: true, reaction: BotReaction.Prepared);

    private void MainTankAimsTheSecondLandslide()
    {
        ai.Move(LandslideAt[0] + LandslideResolves + 0.1f, () => AiMove.ByRole((MainTank, Frame.World2(-2f, 10f))), jitter: 0f);
        ai.Move(LandslideAt[1] + 0.06f, () => AiMove.ByRole((MainTank, Frame.World2(-6.5f, 12.3f))), jitter: 0f, reaction: BotReaction.Prepared);
    }

    private void FreedPrisonersLeaveTheSludge()
    {
        for (var i = 0; i < 3; i++)
        {
            var index = i;
            ai.Move(GaolFallsAt(i) + 0.02f, () => AiMove.ByRole((state.GaolTargets[index], BesideTheChain(index))), jitter: 0f, sprint: true, reaction: BotReaction.Tight);
        }
    }

    private Vector2 BesideTheChain(int index) => Frame.World2(SludgeClearance, GaolWaymarks[index].Y);

    private void RegroupAfterTheChain() => ai.Move(HoleBurstHitAt + 5f, () => AiMove.All(PartySpot));

    private void DodgeTheLandslidesWhereverTitanFaces(SimWorld world)
    {
        foreach (var reaction in new[] { 0.5f, 1.2f })
            ai.Move(LandslideAt[0] + reaction, () => AiMove.ByRole(OutOfTheLandslides(world, PerRole.All.Where(r => r != MainTank))), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(LandslideAt[1] + 0.5f, () => AiMove.ByRole(OutOfTheLandslidesAndGaolsIfInReach(world)), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(LandslideAt[1] + 1.2f, () => AiMove.ByRole(OutOfTheLandslides(world, NotGaoled)), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(LandslideAt[1] + LandslideResolves + 0.05f, () => AiMove.ByRole(AwayFromTheExplodingGaols(world)), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
    }

    private (PartyRole Role, Vector2 Spot)[] OutOfTheLandslides(SimWorld world, IEnumerable<PartyRole> roles)
        => BotsThatMustMove(world, roles, LandslideOffsets, []);

    private (PartyRole Role, Vector2 Spot)[] OutOfTheLandslidesAndGaolsIfInReach(SimWorld world)
    {
        var clearOfBoth = BotsThatMustMove(world, NotGaoled, LandslideOffsets, ExplodingGaolsAndBoulder(world))
            .Where(m => Vector2.Distance(m.Spot, Flat(world.Party.Get(m.Role)!.Position)) <= DodgeReach).ToArray();
        return [.. clearOfBoth, .. OutOfTheLandslides(world, NotGaoled.Except(clearOfBoth.Select(m => m.Role)))];
    }

    private (PartyRole Role, Vector2 Spot)[] AwayFromTheExplodingGaols(SimWorld world)
        => BotsThatMustMove(world, NotGaoled, [], ExplodingGaolsAndBoulder(world));

    private (Vector2 At, float Radius)[] ExplodingGaolsAndBoulder(SimWorld world) => state.GaolTargets
        .Select(world.Party.Get).OfType<SimCharacter>().Select(prisoner => Flat(prisoner.Position))
        .Append(Frame.World2(HoleSpot.X, HoleSpot.Y))
        .Select(at => (at, ExplosionClearance)).ToArray();

    private static (PartyRole Role, Vector2 Spot)[] BotsThatMustMove(SimWorld world, IEnumerable<PartyRole> roles,
        IReadOnlyList<float> landslides, IReadOnlyList<(Vector2 At, float Radius)> explosions)
    {
        if (world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == UwuConstants.BNpcBaseId.Titan) is not { } titan) return [];
        var titanAt = Flat(titan.Position);
        return roles
            .Select(r => (Role: r, Member: world.Party.Get(r)))
            .Where(m => m.Member is { } member && member.IsAlive())
            .Select(m => (m.Role, At: Flat(m.Member!.MoveDestination ?? m.Member.Position)))
            .Select(m => (m.Role, Spot: UwuTitanLandslides.NearestClearSpot(m.At, titanAt, titan.Rotation, landslides, ShrunkArenaRadius, explosions), m.At))
            .Where(m => m.Spot != m.At)
            .Select(m => (m.Role, m.Spot)).ToArray();
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
