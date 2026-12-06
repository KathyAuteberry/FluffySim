using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.UwuNative.WokenTitan.UwuWokenTitanScenario;

namespace AnoMech.Scenarios.UwuNative.WokenTitan;

public sealed class UwuWokenTitanAi : IScenarioAi<UwuWokenTitanState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private const float BesideTitan = 10.5f;
    private const float AroundTheCentre = 9f;
    private const float NorthWest = 315f;
    private const float GatherRadius = 8f;

    private AiManager ai = null!;
    private SimWorld world = null!;
    private UwuWokenTitanState state = null!;

    public void Run(UwuWokenTitanState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world);
        StackOnTitansSideOffTankInFront();
        SidestepBothWeightsOfTheLand();
        OffTankLeavesTheFrontLane(FirstLandslideAt, Frame.FromTitan(-22.5f, BesideTitan));
        StepIntoTheFirstLandslides();
        GatherNorthWest();
        RunOppositeTheJump();
        OffTankBringsTitanToTheCentre();
        GaoledHealerWaitsOnMarkerOne();
        StepIntoTheSecondLandslides();
        FreedHealerDodgesBothLandslides();
        ClearTheBustersCone();
    }

    private UwuTitanFrame Frame => state.Frame;

    private float TankBearing => state.Jump + 180f;

    private static Vector2 Spot(float bearing, float radius)
    {
        var p = UwuSpawn.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void PlaceBesideTitan(float at, float partyAngle, float tankAngle, float tankReach, float? arrival = null) => ai.Move(at, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, r == OffTank ? Frame.FromTitan(tankAngle, tankReach) : Frame.FromTitan(partyAngle, BesideTitan))).ToArray()),
        jitter: 0.2f, arrivalTime: arrival);

    private void PlaceAroundTheCentre(float at, float partyOffset, float tankOffset, float? arrival = null) => ai.Move(at, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, r == OffTank ? Spot(TankBearing + tankOffset, AroundTheCentre) : Spot(TankBearing + partyOffset, AroundTheCentre))).ToArray()),
        jitter: 0.2f, arrivalTime: arrival);

    private void StackOnTitansSideOffTankInFront() => PlaceBesideTitan(0f, 22.5f, 0f, 8f, WeightOfTheLandAt[0] - 0.3f);

    private void SidestepBothWeightsOfTheLand()
    {
        PlaceBesideTitan(WeightOfTheLandAt[0] + 0.05f, 60f, -45f, 9f);
        PlaceBesideTitan(WeightOfTheLandAt[1] + 0.05f, 22.5f, 0f, 8f);
    }

    private void OffTankLeavesTheFrontLane(float landslideAt, Vector2 aside) => ai.Move(landslideAt + 0.06f, () => AiMove.ByRole((OffTank, aside)), jitter: 0f);

    private void StepIntoTheFirstLandslides() => PlaceBesideTitan(FirstLandslideAt + UwuTitanLandslides.FirstResolves + 0.06f, 45f, -45f, BesideTitan);

    private void GatherNorthWest() => ai.Move(17.0f, () => AiMove.All(Spot(NorthWest, GatherRadius)), arrivalTime: JumpAt);

    private void RunOppositeTheJump() => ai.Move(JumpAt + 0.05f, () => AiMove.All(Spot(TankBearing, 10.5f)), jitter: 0.2f, sprint: true);

    private void OffTankBringsTitanToTheCentre()
    {
        PlaceAroundTheCentre(JumpLandsAt + 0.3f, 22.5f, 0f);
        OffTankLeavesTheFrontLane(SecondLandslideAt, Spot(TankBearing - 22.5f, AroundTheCentre));
    }

    private void GaoledHealerWaitsOnMarkerOne()
        => ai.Move(RockThrowAt + 0.3f, () => AiMove.ByRole((state.GaolHealer, Vector2.Zero)), jitter: 0f);

    private void FreedHealerDodgesBothLandslides()
    {
        ai.Move(GaolBrokenAt + 0.05f, () => HealerClearOf(Geometry.TitanLandslideOffsets.ToArray()), jitter: 0f);
        ai.Move(SecondLandslideAt + UwuTitanLandslides.FirstResolves + 0.08f, () => HealerClearOf(Geometry.TitanLandslideAwakenOffsets.ToArray()), jitter: 0f);
    }

    private IAiMove HealerClearOf(float[] offsets)
    {
        var healer = world.Party.Get(state.GaolHealer);
        var from = healer is null ? Vector2.Zero : new Vector2(healer.Position.X, healer.Position.Z);
        return AiMove.ByRole((state.GaolHealer, UwuTitanLandslides.NearestClearSpot(from, Vector2.Zero, TitanFacingTheOffTank, offsets, SecondShrunkArenaRadius)));
    }

    private float TitanFacingTheOffTank
    {
        get
        {
            var tank = Spot(TankBearing, AroundTheCentre);
            return new Placement(Vector3.Zero, 0f).Face(new Vector3(tank.X, 0f, tank.Y)).Rotation;
        }
    }

    private void StepIntoTheSecondLandslides() => PlaceAroundTheCentre(SecondLandslideAt + UwuTitanLandslides.FirstResolves + 0.06f, 45f, -45f);

    private void ClearTheBustersCone() => PlaceAroundTheCentre(SecondLandslideAt + UwuTitanLandslides.SecondAt + UwuTitanLandslides.SecondResolves + 0.3f, 90f, 0f);
}
