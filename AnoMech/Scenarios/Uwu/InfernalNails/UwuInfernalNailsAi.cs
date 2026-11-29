using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.InfernalNails.UwuInfernalNailsScenario;

namespace AnoMech.Scenarios.Uwu.InfernalNails;

public sealed class UwuInfernalNailsAi : IScenarioAi<UwuInfernalNailsState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    public const float BaitRadius = 13f;
    public static readonly int[] BottomRightBaits = [135, 110, 75, 37];
    public static readonly int[] BottomLeftBaits = [270, 295, 330, 368];
    public static readonly int[] ReverseZ = [2, 3, 1, 0];
    private static readonly PartyRole[] Stack = [OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB];

    private AiManager ai = null!;
    private UwuInfernalNailsState state = null!;

    public void Run(UwuInfernalNailsState stateParam, SimWorld world)
    {
        state = stateParam;
        state.NailKillOrder = ReverseZ;
        ai = new AiManager(world);
        OffTankSouthPartyNorth();
        EveryoneNegatesVulcanBurst();
        TakeTrapeziumPositions();
        SearingWindHealerGoesOpposite();
        RangedWalkTheirEruptionsToTheTopNails();
        SearingWindHealerReturns();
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
                (CasterDps, Spot(state.NailRotation + BottomRightBaits[bait], BaitRadius))), jitter: 0f);
        }
        ai.Move(EruptionAt + UwuIfritMechanics.EruptionSets[2] + UwuIfritMechanics.EruptionResolves + 0.05f, () => AiMove.ByRole(
            (PhysRangedDps, StackSpot), (CasterDps, StackSpot)), jitter: 0f);
    }

    private void SearingWindHealerReturns() => ai.Move(InfernoHowlAt + UwuIfritMechanics.SearingWindLands + 18f + 0.2f,
        () => AiMove.ByRole((state.SearingWindHealer, StackSpot)));
}
