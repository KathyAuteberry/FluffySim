using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.WokenTitan.UwuWokenTitanScenario;

namespace AnoMech.Scenarios.Uwu.WokenTitan;

public sealed class UwuWokenTitanAi : IScenarioAi<UwuWokenTitanState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private const float Reach = 10.5f;

    private AiManager ai = null!;
    private UwuWokenTitanState state = null!;

    public void Run(UwuWokenTitanState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        StackOnTitansSideOffTankInFront();
        SidestepBothWeightsOfTheLand();
        OffTankLeavesTheFrontLane();
        StepIntoTheFirstLandslides();
    }

    private UwuTitanFrame Frame => state.Frame;

    private void Place(float at, float partyAngle, float tankAngle, float tankReach, float? arrival = null) => ai.Move(at, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, r == OffTank ? Frame.FromTitan(tankAngle, tankReach) : Frame.FromTitan(partyAngle, Reach))).ToArray()),
        jitter: 0.2f, arrivalTime: arrival);

    private void StackOnTitansSideOffTankInFront() => Place(0f, 22.5f, 0f, 8f, WeightOfTheLandAt[0] - 0.3f);

    private void SidestepBothWeightsOfTheLand()
    {
        Place(WeightOfTheLandAt[0] + 0.05f, 60f, -45f, 9f);
        Place(WeightOfTheLandAt[1] + 0.05f, 22.5f, 0f, 8f);
    }

    private void OffTankLeavesTheFrontLane() => ai.Move(LandslideAt + 0.06f, () => AiMove.ByRole((OffTank, Frame.FromTitan(-22.5f, Reach))), jitter: 0f);

    private void StepIntoTheFirstLandslides() => Place(LandslideAt + UwuTitanLandslides.FirstResolves + 0.06f, 45f, -45f, Reach);
}
