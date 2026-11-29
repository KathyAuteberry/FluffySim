using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.MarioKart.UwuMarioKartScenario;

namespace AnoMech.Scenarios.Uwu.MarioKart;

public sealed class UwuMarioKartAi : IScenarioAi<UwuMarioKartState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private const float Reach = 9f;

    private AiManager ai = null!;
    private UwuMarioKartState state = null!;

    public void Run(UwuMarioKartState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        GatherBesideTitan();
        RunOppositeTheJump();
        OffTankBringsTitanToTheCentre();
        StepIntoTheFirstLandslides();
        ClearTheBustersCone();
    }

    private float TankBearing => state.Jump + 180f;

    private static Vector2 Spot(float bearing, float radius)
    {
        var p = UwuSpawn.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void Place(float at, float partyOffset, float tankOffset, float? arrival = null, bool healerToo = true) => ai.Move(at, () => AiMove.ByRole(
        PerRole.All.Where(r => healerToo || r != state.GaolHealer)
            .Select(r => (r, r == OffTank ? Spot(TankBearing + tankOffset, Reach) : Spot(TankBearing + partyOffset, Reach))).ToArray()),
        jitter: 0.2f, arrivalTime: arrival);

    private void GatherBesideTitan() => ai.Move(0f, () => AiMove.All(Spot(state.Start + 90f, 8f)), arrivalTime: JumpAt);

    private void RunOppositeTheJump() => ai.Move(JumpAt + 0.05f, () => AiMove.All(Spot(TankBearing, 10.5f)), jitter: 0.2f, sprint: true);

    private void OffTankBringsTitanToTheCentre()
    {
        Place(JumpLandsAt + 0.3f, 22.5f, 0f, healerToo: true, arrival: GaolAt - 0.5f);
        ai.Move(GaolBrokenAt + 0.05f, () => AiMove.ByRole((state.GaolHealer, Spot(TankBearing + 22.5f, Reach))), jitter: 0.2f);
        ai.Move(LandslideAt + 0.06f, () => AiMove.ByRole((OffTank, Spot(TankBearing - 22.5f, Reach))), jitter: 0f);
    }

    private void StepIntoTheFirstLandslides() => Place(LandslideAt + UwuTitanLandslides.FirstResolves + 0.06f, 45f, -45f);

    private void ClearTheBustersCone() => Place(LandslideAt + UwuTitanLandslides.SecondAt + UwuTitanLandslides.SecondResolves + 0.3f, 90f, 0f);
}
