using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.InfernalNails.UwuInfernalNailsScenario;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.InfernalNails;

public sealed class UwuInfernalNailsAi : IScenarioAi<UwuInfernalNailsState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public const float BaitRadius = 13f;
    public static readonly int[] BottomRightBaits = [135, 110, 75, 37];
    public static readonly int[] BottomLeftBaits = [270, 295, 330, 368];
    public static readonly int[] ReverseZ = [2, 3, 1, 0];
    private static readonly PartyRole[] Stack = [OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB];
    private static readonly int[] CycloneRangedBaits = [135, 105, 75, 45];
    private static readonly PartyRole[] CycloneStack = [OffTank, MeleeDpsA, MeleeDpsB];
    private const float DashWaitRadius = 16.5f;
    private const float WaitAhead = 40f;

    private AiManager ai = null!;
    private UwuInfernalNailsState state = null!;

    public void Run(UwuInfernalNailsState stateParam, SimWorld world)
    {
        state = stateParam;
        state.NailKillOrder = ReverseZ;
        ai = new AiManager(world, BotReaction.Read);
        OffTankSouthPartyNorth();
        EveryoneNegatesVulcanBurst();
        MainTankProvokesIfritAfterTheThirdIncinerate(world);
        TakeTrapeziumPositions();
        SearingWindHealerGoesOpposite();
        RangedWalkTheirEruptionsToTheTopNails();
        SearingWindHealerReturns();
        GatherTowardsTheLastNail();
        PullIfritToTheLastNailsIntercardinal();
        FirstCycloneSearingWindHealerGoesBottomLeft();
        RangedBaitEruptionsAntiClockwiseIntoTheStack();
        FirstCycloneSearingWindHealerRotatesOppositeTheParty();
        CycloneSearingWindHealersSwapSides();
        WaitBesideTheBlueIfritsLine();
        RunAntiClockwiseOppositeTheBlueIfritOnceItHasDashed();
    }

    private float Top => UwuNails.TopBearing(state.NailRotation);
    private Vector2 StackSpot => Spot(Top + 180f, 2.5f);

    private static Vector2 Spot(float bearing, float radius)
    {
        var p = UwuSpawn.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void OffTankSouthPartyNorth() => ai.Move(0f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, r == OffTank ? new Vector2(0f, 5.5f) : new Vector2(0f, -3f))).ToArray()), arrivalTime: HellfireAt - 0.2f);

    private void EveryoneNegatesVulcanBurst()
    {
        foreach (var role in PerRole.All) ai.UseAction(VulcanBurstAt - 2.5f, role, KnockbackImmunity.ActionId);
    }

    private void MainTankProvokesIfritAfterTheThirdIncinerate(SimWorld world) => ai.UseAction(IncinerateAt[2] + 0.8f, MainTank, Enmity.ProvokeActionId,
        () => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == UwuConstants.BNpcBaseId.Ifrit));

    private void TakeTrapeziumPositions() => ai.Move(NailsAt + 0.1f, () => AiMove.ByRole(
        Stack.Select(r => (r, StackSpot))
            .Append((MainTank, Spot(Top, 3f)))
            .Append((PhysRangedDps, Spot(state.NailRotation + BottomLeftBaits[0], BaitRadius)))
            .Append((CasterDps, Spot(state.NailRotation + BottomRightBaits[0], BaitRadius))).ToArray()),
        arrivalTime: InfernoHowlAt - 0.3f);

    private void SearingWindHealerGoesOpposite() => ai.Move(InfernoHowlAt + 0.1f, () => AiMove.ByRole(
        (state.SearingWindHealer, Spot(Top + 180f, 18.5f))), jitter: 0f);

    private void RangedWalkTheirEruptionsToTheTopNails()
    {
        for (var k = 1; k < 4; k++)
        {
            var bait = k;
            ai.Move(EruptionAt + UwuIfritMechanics.EruptionSets[k - 1] + 0.06f, () => AiMove.ByRole(
                (PhysRangedDps, Spot(state.NailRotation + BottomLeftBaits[bait], BaitRadius)),
                (CasterDps, Spot(state.NailRotation + BottomRightBaits[bait], BaitRadius))), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        }
        ai.Move(EruptionAt + UwuIfritMechanics.EruptionSets[2] + UwuIfritMechanics.EruptionResolves + 0.05f, () => AiMove.ByRole(
            (PhysRangedDps, StackSpot), (CasterDps, StackSpot)), jitter: 0f, reaction: BotReaction.Quick);
    }

    private void SearingWindHealerReturns() => ai.Move(InfernoHowlAt + UwuIfritMechanics.SearingWindLands + 18f + 0.2f,
        () => AiMove.ByRole((state.SearingWindHealer, StackSpot)));

    private float Corner => state.NailRotation % 90 == 0 ? state.NailRotation - 45 : state.NailRotation;

    private Vector2 FromCorner(float bearing, float radius) => Spot(Corner + bearing, radius);

    private Vector2 CycloneStackSpot => FromCorner(0, 15f);

    private void GatherTowardsTheLastNail() => ai.Move(NailDiesAt[3] + 0.5f, () => AiMove.All(FromCorner(0, 8f)), arrivalTime: SecondHellfireAt);

    private void PullIfritToTheLastNailsIntercardinal() => ai.Move(SecondHellfireAt + 3.2f, () => AiMove.ByRole(
        CycloneStack.Select(r => (r, CycloneStackSpot))
            .Append((MainTank, FromCorner(0, 17f)))
            .Append((RegenHealer, CycloneStackSpot)).Append((ShieldHealer, CycloneStackSpot))
            .Append((PhysRangedDps, FromCorner(CycloneRangedBaits[0], 16f))).Append((CasterDps, FromCorner(CycloneRangedBaits[0], 16f))).ToArray()),
        arrivalTime: SecondHowlAt);

    private void FirstCycloneSearingWindHealerGoesBottomLeft() => ai.Move(SecondHowlAt + 0.1f, () => AiMove.ByRole(
        (state.CycloneSearingWindHealer, FromCorner(-135, 17f))), jitter: 0f);

    private void RangedBaitEruptionsAntiClockwiseIntoTheStack()
    {
        for (var k = 1; k < 4; k++)
        {
            var bait = k;
            ai.Move(SecondEruptionAt + UwuIfritMechanics.EruptionSets[k - 1] + 0.06f, () => AiMove.ByRole(
                (PhysRangedDps, FromCorner(CycloneRangedBaits[bait], 16f)), (CasterDps, FromCorner(CycloneRangedBaits[bait], 16f))), jitter: 0.2f, reaction: BotReaction.Tight);
        }
        ai.Move(SecondEruptionAt + UwuIfritMechanics.EruptionSets[3] + 0.06f, () => AiMove.ByRole(
            (PhysRangedDps, CycloneStackSpot), (CasterDps, CycloneStackSpot)), jitter: 0.2f, reaction: BotReaction.Tight);
    }

    private void FirstCycloneSearingWindHealerRotatesOppositeTheParty() => ai.Move(SecondEruptionAt + 3.0f, () => AiMove.ByRole(
        (state.CycloneSearingWindHealer, FromCorner(180, 17f))), jitter: 0f, arrivalTime: FirstCycloneAt + 1f);

    private void CycloneSearingWindHealersSwapSides() => ai.Move(ThirdHowlAt + 0.1f, () => AiMove.ByRole(
        (state.CycloneSearingWindHealer, FromCorner(-135, 17f)), (state.LastSearingWindHealer, FromCorner(135, 17f))), jitter: 0f);

    private float PartyEnd => state.DashBearings[0] + 180f;

    private void WaitBesideTheBlueIfritsLine() => ai.Move(FlamingCrushAt + 1.0f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, Spot(PartyEnd + WaitAhead + (r == state.LastSearingWindHealer ? 180f : 0f), DashWaitRadius))).ToArray()),
        jitter: 0.2f, arrivalTime: IfritsAppearAt);

    private void RunAntiClockwiseOppositeTheBlueIfritOnceItHasDashed() => ai.Move(DashAt[0] + DashResolves + 0.1f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, Spot(PartyEnd + (r == state.LastSearingWindHealer ? 180f : 0f), DashWaitRadius))).ToArray()), jitter: 0.2f, reaction: BotReaction.Prepared);
}
