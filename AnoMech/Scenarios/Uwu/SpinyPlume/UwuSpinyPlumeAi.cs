using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.SpinyPlume.UwuSpinyPlumeScenario;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu.SpinyPlume;

public sealed class UwuSpinyPlumeAi : IScenarioAi<UwuSpinyPlumeState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private static readonly Vector2 PartyStack = new(-6.5f, 4.5f);
    private static readonly Vector2 GarudaWest = new(-6.5f, 0f);
    private static readonly Vector2 MainTankNorthOfGaruda = TankDrag.Hold(GarudaWest, float.Pi, Geometry.GarudaTankDistance);

    private AiManager ai = null!;

    public void Run(UwuSpinyPlumeState state, SimWorld world)
    {
        ai = new AiManager(world);
        HealersEastTankInFront();
        MainTankDodgesSlipstream(5.2f, TankDrag.Hold(Vector2.Zero, -float.Pi / 2, Geometry.GarudaTankDistance), returnAt: null);
        DragGarudaWestAndStackSouthOfHer();
        MainTankDodgesSlipstream(20.5f, TankDrag.Hold(GarudaWest, float.Pi / 2, Geometry.GarudaTankDistance), returnAt: 23.0f);
        SpreadOutOfFeatherRainsAndGigastorm();
        OffTankCleansesInTheShield();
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
        ai.Move(13.0f, () => AiMove.ByRole((MainTank, TankDrag.Pull(Vector2.Zero, GarudaWest, Geometry.GarudaTankDistance))), jitter: 0f);
        ai.Move(15.0f, () => AiMove.ByRole((MainTank, MainTankNorthOfGaruda)), jitter: 0f);
        ai.Move(10.5f, () => AiMove.ByRole((OffTank, new(-11f, 0.3f))), jitter: 0f, arrivalTime: 15.5f);
    }

    private void SpreadOutOfFeatherRainsAndGigastorm()
    {
        ai.Move(FeatherRainAt + 0.05f, () => AiMove.ByRole(
            (MainTank, new(-6.5f, -8f)), (OffTank, new(-12f, 7f)),
            (RegenHealer, Around(90)), (ShieldHealer, Around(117)), (MeleeDpsA, Around(144)), (MeleeDpsB, Around(171)),
            (PhysRangedDps, Around(198)), (CasterDps, Around(225))), jitter: 0f);
    }

    private static Vector2 Around(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 5f);
        return PartyStack + new Vector2(p.X, p.Z);
    }

    private void OffTankCleansesInTheShield() => ai.Move(ShieldAt + 0.1f, () => AiMove.ByRole((OffTank, new(-7f, 1f))), jitter: 0f);
}
