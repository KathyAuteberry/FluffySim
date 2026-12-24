using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.WokenTitan.UwuWokenTitanScenario;

namespace AnoMech.Scenarios.UwuNative.WokenTitan;

public sealed class UwuWokenTitanAi : IScenarioAi<UwuWokenTitanState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private const float BesideTitan = 7.5f;
    private const float BesideTitanAngle = 68f;
    private const float AroundTheCentre = 9f;
    private const float FirstArenaRadius = 16f;

    private AiManager ai = null!;
    private SimWorld world = null!;
    private UwuWokenTitanState state = null!;

    public void Run(UwuWokenTitanState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);
        StackNorthWestOfTitan();
        CrossToTitansEastSideForTheSecondWeights();
        DropDownTheEastSideAfterTheSecondWeights();
        DodgeBothLandslideSets(FirstLandslideAt, FirstArenaRadius);
        GatherBesideTitan();
        RunOppositeTheJump();
        PartyBehindTheGaolOffTankInFront();
        GaoledHealerWaitsOnMarkerOne();
        DodgeBothLandslideSets(SecondLandslideAt, SecondShrunkArenaRadius);
        ClearTheBustersCone();
    }

    private UwuTitanFrame Frame => state.Frame;

    private float TankBearing => state.Jump + 180f;

    private static Vector2 Spot(float bearing, float radius)
    {
        var p = UwuSpawn.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void Place(float at, Vector2 party, Vector2 offTank, float? arrival = null, PartyRole? except = null) => ai.Move(at, () => AiMove.ByRole(
        PerRole.All.Where(r => r != except).Select(r => (r, r == OffTank ? offTank : party)).ToArray()), jitter: 0.2f, arrivalTime: arrival);

    private void PlaceAroundTheCentre(float at, float partyOffset, float tankOffset, float? arrival = null, PartyRole? except = null)
        => Place(at, Spot(TankBearing + partyOffset, AroundTheCentre), Spot(TankBearing + tankOffset, AroundTheCentre), arrival, except);

    private void Stack(float at, Vector2 spot, float? arrival = null)
        => ai.Move(at, () => AiMove.All(spot), jitter: 0.2f, arrivalTime: arrival, reaction: BotReaction.Prepared);

    private void StackNorthWestOfTitan()
        => Stack(0f, Frame.FromTitan(-BesideTitanAngle, BesideTitan), WeightOfTheLandAt[0] - 0.3f);

    private void CrossToTitansEastSideForTheSecondWeights()
        => Stack(WeightOfTheLandAt[0] + 0.05f, Frame.FromTitan(BesideTitanAngle, BesideTitan));

    private void DropDownTheEastSideAfterTheSecondWeights()
        => Stack(WeightOfTheLandAt[1] + 0.05f, Frame.FromTitan(33f, 13f));

    private void GatherBesideTitan() => ai.Move(17.0f, () => AiMove.All(Spot(Frame.Cardinal + 90f, 8f)), arrivalTime: JumpAt);

    private void RunOppositeTheJump() => ai.Move(JumpAt + 0.05f, () => AiMove.All(Spot(TankBearing, 10.5f)), jitter: 0.2f, sprint: true, reaction: BotReaction.Tight);

    private void PartyBehindTheGaolOffTankInFront() => PlaceAroundTheCentre(JumpLandsAt + 0.3f, 22.5f, 0f, arrival: GaolAt - 0.5f, except: state.GaolHealer);

    private void GaoledHealerWaitsOnMarkerOne()
        => ai.Move(RockThrowAt + 0.3f, () => AiMove.ByRole((state.GaolHealer, Vector2.Zero)), jitter: 0f, arrivalTime: GaolAt - 0.3f);

    private void DodgeBothLandslideSets(float castAt, float arenaRadius)
    {
        var first = UwuConstants.Geometry.TitanLandslideOffsets.ToArray();
        var second = UwuConstants.Geometry.TitanLandslideAwakenOffsets.ToArray();
        foreach (var reaction in new[] { 0.1f, 0.5f, 1.2f })
            ai.Move(castAt + reaction, () => AiMove.ByRole(StepOutOf(first, arenaRadius)), jitter: 0f, sprint: true, reaction: BotReaction.Tight);
        foreach (var reaction in new[] { 0.06f, 0.6f })
            ai.Move(castAt + UwuTitanLandslides.FirstResolves + reaction, () => AiMove.ByRole(StepOutOf(second, arenaRadius)), jitter: 0f, sprint: true, reaction: BotReaction.Tight);
    }

    private (PartyRole Role, Vector2 Spot)[] StepOutOf(float[] offsets, float arenaRadius)
    {
        if (world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == UwuConstants.BNpcBaseId.Titan) is not { } titan) return [];
        var titanAt = Flat(titan.Position);
        return PerRole.All
            .Select(r => (Role: r, Member: world.Party.Get(r)))
            .Where(m => m.Member is { } member && member.IsAlive() && !member.MovementLocked)
            .Select(m => (m.Role, At: Flat(m.Member!.MoveDestination ?? m.Member.Position)))
            .Select(m => (m.Role, Spot: UwuTitanLandslides.NearestClearSpot(m.At, titanAt, titan.Rotation, offsets, arenaRadius), m.At))
            .Where(m => m.Spot != m.At)
            .Select(m => (m.Role, m.Spot)).ToArray();
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private void ClearTheBustersCone() => PlaceAroundTheCentre(SecondLandslideAt + UwuTitanLandslides.SecondAt + UwuTitanLandslides.SecondResolves + 0.3f, 90f, 0f);
}
