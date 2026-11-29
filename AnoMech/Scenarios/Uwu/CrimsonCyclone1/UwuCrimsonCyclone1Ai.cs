using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.CrimsonCyclone1.UwuCrimsonCyclone1Scenario;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone1;

public sealed class UwuCrimsonCyclone1Ai : IScenarioAi<UwuCrimsonCyclone1State>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private static readonly int[] RangedBaits = [135, 105, 75, 45];
    private static readonly PartyRole[] Stack = [OffTank, MeleeDpsA, MeleeDpsB];

    private AiManager ai = null!;
    private UwuCrimsonCyclone1State state = null!;

    public void Run(UwuCrimsonCyclone1State stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        GatherTowardsTheLastNail();
        PullIfritToTheLastNailsIntercardinal();
        FirstSearingWindHealerGoesBottomLeft();
        RangedBaitEruptionsAntiClockwiseIntoTheStack();
        FirstSearingWindHealerRotatesOppositeTheParty();
        SearingWindHealersSwapSides();
    }

    private float Corner => state.NailRotation % 90 == 0 ? state.NailRotation - 45 : state.NailRotation;

    private Vector2 Spot(float bearingFromCorner, float radius)
    {
        var p = UwuSpawn.Polar(Corner + bearingFromCorner, radius);
        return new Vector2(p.X, p.Z);
    }

    private Vector2 StackSpot => Spot(0, 15f);

    private void GatherTowardsTheLastNail() => ai.Move(0f, () => AiMove.All(Spot(0, 8f)), arrivalTime: HellfireAt);

    private void PullIfritToTheLastNailsIntercardinal() => ai.Move(HellfireAt + 3.2f, () => AiMove.ByRole(
        Stack.Select(r => (r, StackSpot))
            .Append((MainTank, Spot(0, 17f)))
            .Append((RegenHealer, StackSpot)).Append((ShieldHealer, StackSpot))
            .Append((PhysRangedDps, Spot(RangedBaits[0], 16f))).Append((CasterDps, Spot(RangedBaits[0], 16f))).ToArray()),
        arrivalTime: FirstHowlAt);

    private void FirstSearingWindHealerGoesBottomLeft() => ai.Move(FirstHowlAt + 0.1f, () => AiMove.ByRole(
        (state.FirstSearingWindHealer, Spot(-135, 17f))), jitter: 0f);

    private void RangedBaitEruptionsAntiClockwiseIntoTheStack()
    {
        for (var k = 1; k < 4; k++)
        {
            var bait = k;
            ai.Move(EruptionAt + UwuIfritMechanics.EruptionSets[k - 1] + 0.06f, () => AiMove.ByRole(
                (PhysRangedDps, Spot(RangedBaits[bait], 16f)), (CasterDps, Spot(RangedBaits[bait], 16f))), jitter: 0.2f);
        }
        ai.Move(EruptionAt + UwuIfritMechanics.EruptionSets[3] + 0.06f, () => AiMove.ByRole(
            (PhysRangedDps, StackSpot), (CasterDps, StackSpot)), jitter: 0.2f);
    }

    private void FirstSearingWindHealerRotatesOppositeTheParty() => ai.Move(EruptionAt + 3.0f, () => AiMove.ByRole(
        (state.FirstSearingWindHealer, Spot(180, 17f))), jitter: 0f, arrivalTime: CrimsonCycloneAt + 1f);

    private void SearingWindHealersSwapSides() => ai.Move(SecondHowlAt + 0.1f, () => AiMove.ByRole(
        (state.FirstSearingWindHealer, Spot(-135, 17f)), (state.SecondSearingWindHealer, Spot(135, 17f))), jitter: 0f);
}
