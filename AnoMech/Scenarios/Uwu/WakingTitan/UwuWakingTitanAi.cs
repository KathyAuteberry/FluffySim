using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.WakingTitan.UwuWakingTitanScenario;

namespace AnoMech.Scenarios.Uwu.WakingTitan;

public sealed class UwuWakingTitanAi : IScenarioAi<UwuWakingTitanState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private static readonly Vector2 NorthStack = new(0f, -8f);
    private static readonly Vector2 TankSpot = new(0f, 6.5f);
    private static readonly Sign[] GaolMarkers = [Sign.Attack1, Sign.Attack2, Sign.Attack3];
    private static readonly float[] GaolWaitDistance = [13f, 17f, 21f];

    private AiManager ai = null!;
    private UwuWakingTitanState state = null!;

    public void Run(UwuWakingTitanState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        TankSouthPartyNorth();
        StackThenSplitForWeightsOfTheLand();
        RunOppositeTheJump();
        StandBesideTitanForTheKnockback();
        MarkTheGaolsNorthToSouth();
        WalkOutOfTheHoleBeforeTheLastBoulder();
        GaolsStepIntoTheirSlotsAfterTheFirstLandslide();
        MainTankAimsTheSecondLandslide();
        RegroupAfterTheChain();
    }

    private UwuTitanFrame Frame => state.Frame;
    private IEnumerable<PartyRole> NotGaoled => PerRole.All.Where(r => r != MainTank && !state.GaolTargets.Contains(r));
    private Vector2 PartySpot => Frame.World2(9f, -12.5f);

    private void TankSouthPartyNorth()
    {
        ai.Move(0f, () => AiMove.ByRole(
            PerRole.All.Select(r => (r, r == MainTank ? new Vector2(0f, 17.5f) : new Vector2(0f, -17.5f))).ToArray()), arrivalTime: GeocrushLandingAt + 2.5f);
        ai.Move(GeocrushLandingAt + 3.3f, () => AiMove.ByRole(
            PerRole.All.Select(r => (r, r == MainTank ? TankSpot : NorthStack)).ToArray()), arrivalTime: RockBusterAt - 2f);
    }

    private void StackThenSplitForWeightsOfTheLand()
    {
        var stack = PerRole.All.Where(r => r != MainTank).ToArray();
        ai.Move(WeightOfTheLandAt[0] + 0.05f, () => AiMove.ByRole(
            stack.Select((r, i) => (r, NorthStack + new Vector2(i % 2 == 0 ? -7f : 7f, 0f))).Append((MainTank, new Vector2(6.5f, 6f))).ToArray()),
            jitter: 0.2f);
        ai.Move(WeightOfTheLandAt[1] + 0.05f, () => AiMove.ByRole(
            stack.Select(r => (r, NorthStack)).Append((MainTank, TankSpot)).ToArray()), jitter: 0.2f);
    }

    private void RunOppositeTheJump() => ai.Move(JumpAt - 0.4f, () => AiMove.All(Frame.World2(0f, 10f)), sprint: true);

    private void StandBesideTitanForTheKnockback() => ai.Move(JumpLandsAt + 0.2f, () => AiMove.All(Frame.World2(0.57f, -9.33f)),
        jitter: 0.1f, arrivalTime: UpheavalHitAt - 1f);

    private void MarkTheGaolsNorthToSouth() => ai.Automarker(RockThrowAt + 0.1f, () =>
        state.GaolTargets.Select((r, i) => (r, GaolMarkers[i])).ToDictionary(p => p.r, p => p.Item2));

    private void WalkOutOfTheHoleBeforeTheLastBoulder()
    {
        ai.Move(BoulderBurstHitAt + 0.05f, () => AiMove.ByRole(
            NotGaoled.Select(r => (r, PartySpot))
                .Append((MainTank, Frame.World2(-0.5f, 15f)))
                .Concat(state.GaolTargets.Select((r, i) => (r, Frame.FromTitan(21.5f, GaolWaitDistance[i])))).ToArray()),
            jitter: 0.1f, sprint: true);
        ai.Move(LandslideAt[0] + 0.06f, () => AiMove.ByRole((MainTank, Frame.World2(-4.5f, 14.5f))), jitter: 0f);
    }

    private void GaolsStepIntoTheirSlotsAfterTheFirstLandslide() => ai.Move(LandslideAt[0] + LandslideResolves + 0.07f, () => AiMove.ByRole(
        state.GaolTargets.Select((r, i) => (r, Frame.World2(GaolSlot(i).X, GaolSlot(i).Y))).ToArray()), jitter: 0f, sprint: true);

    private void MainTankAimsTheSecondLandslide()
    {
        ai.Move(LandslideAt[0] + LandslideResolves + 0.1f, () => AiMove.ByRole((MainTank, Frame.World2(-2f, 10f))), jitter: 0f);
        ai.Move(LandslideAt[1] + 0.06f, () => AiMove.ByRole((MainTank, Frame.World2(-6f, 10.3f))), jitter: 0f);
    }

    private void RegroupAfterTheChain() => ai.Move(HoleBurstHitAt + 5f, () => AiMove.All(PartySpot));
}
