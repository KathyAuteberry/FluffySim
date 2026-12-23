using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.Friction.UwuFrictionScenario;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Friction;

public sealed class UwuFrictionAi : IScenarioAi<UwuFrictionState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly Vector2 PartyStack = new(-6.5f, 4.5f);
    private static readonly Vector2 GarudaWest = new(-6.5f, 0f);
    private static readonly Vector2 MainTankNorthOfGaruda = TankDrag.Hold(GarudaWest, float.Pi, Geometry.GarudaTankDistance);
    private static readonly Vector2 WaitOutsideGigastorm = new(-1.5f, 2.5f);
    private static readonly Vector2 InsideEdge = new(-5f, 0f);
    private static readonly Vector2 OutsideEdge = new(-2.8f, 0f);
    private static readonly Vector2 OutsideStack = new(-2f, 0.5f);

    private AiManager ai = null!;

    public void Run(UwuFrictionState state, SimWorld world)
    {
        ai = new AiManager(world, BotReaction.Read);
        HealersEastTankInFront();
        MainTankDodgesSlipstream(5.2f, TankDrag.Hold(Vector2.Zero, -float.Pi / 2, Geometry.GarudaTankDistance), returnAt: null);
        DragGarudaWestAndStackSouthOfHer();
        MainTankDodgesSlipstream(20.5f, TankDrag.Hold(GarudaWest, float.Pi / 2, Geometry.GarudaTankDistance), returnAt: 23.0f);
        SpreadOutOfFeatherRainsAndGigastorm();
        WaitOutOfGigastorm();
        OffTankCleansesInTheShield();
        StackOnTheShieldEdgeWithMeleeOutside();
        OffTankJoinsTheMeleeOutside();
        EveryoneStacksOutsideForTheSecondFriction();
        MeleeCleanseOneAtATime();
        SpreadEastForFeatherRains();
    }

    private void HealersEastTankInFront() => ai.Move(0f, () => AiMove.ByRole(
        (MainTank, new(0f, -3f)), (OffTank, new(4.5f, 0f)), (RegenHealer, new(9f, -1.5f)), (ShieldHealer, new(9f, 1.5f)),
        (MeleeDpsA, new(-3f, 3f)), (MeleeDpsB, new(-4f, 1.5f)), (PhysRangedDps, new(-2f, 4.5f)), (CasterDps, new(-4.5f, 3.5f))),
        arrivalTime: 4.5f);

    private void MainTankDodgesSlipstream(float at, Vector2 aside, float? returnAt)
    {
        ai.Move(at, () => AiMove.ByRole((MainTank, aside)), jitter: 0f);
        if (returnAt is { } back) ai.Move(back, () => AiMove.ByRole((MainTank, MainTankNorthOfGaruda)), jitter: 0f);
    }

    private void DragGarudaWestAndStackSouthOfHer()
    {
        ai.Move(10.5f, () => AiMove.ByRole(
            (RegenHealer, PartyStack), (ShieldHealer, PartyStack), (MeleeDpsA, PartyStack), (MeleeDpsB, PartyStack),
            (PhysRangedDps, PartyStack), (CasterDps, PartyStack)), arrivalTime: 15.5f);
        ai.Move(13.0f, () => AiMove.ByRole((MainTank, TankDrag.Pull(Vector2.Zero, GarudaWest, Geometry.GarudaTankDistance))), jitter: 0f, reaction: BotReaction.Prepared);
        ai.Move(15.0f, () => AiMove.ByRole((MainTank, MainTankNorthOfGaruda)), jitter: 0f);
        ai.Move(10.5f, () => AiMove.ByRole((OffTank, new(-11f, 0.3f))), jitter: 0f, arrivalTime: 15.5f);
    }

    private void SpreadOutOfFeatherRainsAndGigastorm() => ai.Move(FirstFeatherRainAt - 1.4f, () => AiMove.ByRole(
        (MainTank, new(-6.5f, -8f)), (OffTank, new(-12f, 7f)),
        (RegenHealer, AroundTheStack(90)), (ShieldHealer, AroundTheStack(117)), (MeleeDpsA, AroundTheStack(144)), (MeleeDpsB, AroundTheStack(171)),
        (PhysRangedDps, AroundTheStack(198)), (CasterDps, AroundTheStack(225))), jitter: 0f, reaction: BotReaction.Prepared);

    private static Vector2 AroundTheStack(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 5f);
        return PartyStack + new Vector2(p.X, p.Z);
    }

    private void WaitOutOfGigastorm() => ai.Move(GigastormAt - 0.62f, () => AiMove.All(WaitOutsideGigastorm), arrivalTime: GigastormAt + 2.68f);

    private void OffTankCleansesInTheShield() => ai.Move(ShieldAt + 0.1f, () => AiMove.ByRole((OffTank, InsideEdge)), jitter: 0f);

    private void StackOnTheShieldEdgeWithMeleeOutside() => ai.Move(ShieldAt + 1f, () => AiMove.ByRole(
        (MainTank, InsideEdge), (RegenHealer, InsideEdge), (ShieldHealer, InsideEdge), (PhysRangedDps, InsideEdge), (CasterDps, InsideEdge),
        (MeleeDpsA, OutsideEdge), (MeleeDpsB, OutsideEdge)), jitter: 0.2f, arrivalTime: FrictionAt[0]);

    private void OffTankJoinsTheMeleeOutside() => ai.Move(ShieldAt + 3f, () => AiMove.ByRole((OffTank, OutsideEdge)), jitter: 0.2f);

    private void EveryoneStacksOutsideForTheSecondFriction() => ai.Move(FrictionAt[0] + FrictionCastTime + 0.3f, () => AiMove.All(OutsideStack),
        jitter: 0.2f, arrivalTime: FrictionAt[1] + 1f);

    private void MeleeCleanseOneAtATime()
    {
        ai.Move(60.0f, () => AiMove.ByRole((MeleeDpsA, InsideEdge)), jitter: 0f);
        ai.Move(63.7f, () => AiMove.ByRole((MeleeDpsB, new Vector2(-6f, 1.5f))), jitter: 0f);
    }

    private void SpreadEastForFeatherRains() => ai.Move(SecondFeatherRainAt - 1.4f, () => AiMove.ByRole(
        (MainTank, AroundOutside(0)), (OffTank, AroundOutside(30)), (RegenHealer, AroundOutside(60)), (ShieldHealer, AroundOutside(90)),
        (PhysRangedDps, AroundOutside(120)), (CasterDps, AroundOutside(150)),
        (MeleeDpsA, new(-8f, -3f)), (MeleeDpsB, new(-10f, 3f))), jitter: 0f, reaction: BotReaction.Prepared);

    private static Vector2 AroundOutside(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 4.5f);
        return OutsideStack + new Vector2(p.X, p.Z);
    }
}
