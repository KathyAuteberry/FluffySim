using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.Friction.UwuFrictionScenario;

namespace AnoMech.Scenarios.Uwu.Friction;

public sealed class UwuFrictionAi : IScenarioAi<UwuFrictionState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private static readonly Vector2 WaitOutsideGigastorm = new(-1.5f, 2.5f);
    private static readonly Vector2 InsideEdge = new(-5f, 0f);
    private static readonly Vector2 OutsideEdge = new(-2.8f, 0f);
    private static readonly Vector2 OutsideStack = new(-2f, 0.5f);

    private AiManager ai = null!;

    public void Run(UwuFrictionState state, SimWorld world)
    {
        ai = new AiManager(world);
        WaitOutOfGigastorm();
        OffTankCleansesInTheShield();
        StackOnTheShieldEdgeWithMeleeOutside();
        OffTankJoinsTheMeleeOutside();
        EveryoneStacksOutsideForTheSecondFriction();
        MeleeCleanseOneAtATime();
        SpreadEastForFeatherRains();
    }

    private void WaitOutOfGigastorm() => ai.Move(0f, () => AiMove.All(WaitOutsideGigastorm), arrivalTime: 3.3f);

    private void OffTankCleansesInTheShield() => ai.Move(ShieldAt + 0.1f, () => AiMove.ByRole((OffTank, InsideEdge)), jitter: 0f);

    private void StackOnTheShieldEdgeWithMeleeOutside()
    {
        ai.Move(ShieldAt + 1f, () => AiMove.ByRole(
            (MainTank, InsideEdge), (RegenHealer, InsideEdge), (ShieldHealer, InsideEdge), (PhysRangedDps, InsideEdge), (CasterDps, InsideEdge),
            (MeleeDpsA, OutsideEdge), (MeleeDpsB, OutsideEdge)), jitter: 0.2f, arrivalTime: FrictionAt[0]);
    }

    private void OffTankJoinsTheMeleeOutside() => ai.Move(ShieldAt + 3f, () => AiMove.ByRole((OffTank, OutsideEdge)), jitter: 0.2f);

    private void EveryoneStacksOutsideForTheSecondFriction() => ai.Move(FrictionAt[0] + FrictionCastTime + 0.3f, () => AiMove.All(OutsideStack),
        jitter: 0.2f, arrivalTime: FrictionAt[1] + 1f);

    private void MeleeCleanseOneAtATime()
    {
        ai.Move(23.0f, () => AiMove.ByRole((MeleeDpsA, InsideEdge)), jitter: 0f);
        ai.Move(26.7f, () => AiMove.ByRole((MeleeDpsB, new Vector2(-6f, 1.5f))), jitter: 0f);
    }

    private void SpreadEastForFeatherRains()
    {
        ai.Move(FeatherRainAt + 0.05f, () => AiMove.ByRole(
            (MainTank, Around(0)), (OffTank, Around(30)), (RegenHealer, Around(60)), (ShieldHealer, Around(90)),
            (PhysRangedDps, Around(120)), (CasterDps, Around(150)),
            (MeleeDpsA, new(-8f, -3f)), (MeleeDpsB, new(-10f, 3f))), jitter: 0f);
    }

    private static Vector2 Around(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 4.5f);
        return OutsideStack + new Vector2(p.X, p.Z);
    }
}
