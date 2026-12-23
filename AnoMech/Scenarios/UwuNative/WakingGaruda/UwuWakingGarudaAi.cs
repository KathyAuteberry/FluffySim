using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.WakingGaruda.UwuWakingGarudaScenario;

namespace AnoMech.Scenarios.UwuNative.WakingGaruda;

public sealed class UwuWakingGarudaAi : IScenarioAi<UwuWakingGarudaState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly Vector2 PartyStack = new(0f, 3f);
    private static readonly Vector2 FirstBait = new(0f, -6f);
    private static readonly Vector2 FirstDodge = new(-4f, -4f);
    private static readonly Vector2 WestTether = new(-14f, 0f);
    private static readonly Vector2 EastTether = new(14f, 0f);
    private static readonly PartyRole[] Stack = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps];
    private static readonly Vector3 GarudaSecond = new(-5.93f, 0, -3.33f);
    private static readonly Vector3 GarudaLast = new(-6.26f, 0, -4.37f);

    private AiManager ai = null!;

    public void Run(UwuWakingGarudaState state, SimWorld world)
    {
        ai = new AiManager(world, BotReaction.Read);
        StackSouthOfGaruda();
        MainTankBaitsAndDodgesSlipstream(FirstSlipstreamAt, FirstBait, FirstDodge);
        OffTankAndCasterTakeTheMesohighs();
        MainTankTakesDownburst();
        SpreadForFeatherRains();
        RegroupSouthEast();
        MainTankBaitsAndDodgesSlipstream(SecondSlipstreamAt, Front(GarudaSecond, -2.49f, 3f), new(-3f, -6f));
        StepOutOfWickedWheelThenIntoIt();
    }

    private void StackSouthOfGaruda() => ai.Move(0f, () => AiMove.ByRole(
        Stack.Select(r => (r, PartyStack)).Append((MainTank, FirstBait)).Append((OffTank, PartyStack)).Append((CasterDps, PartyStack)).ToArray()),
        arrivalTime: 8f);

    private void MainTankBaitsAndDodgesSlipstream(float castAt, Vector2 bait, Vector2 dodge)
    {
        ai.Move(castAt - 2.5f, () => AiMove.ByRole((MainTank, bait)), jitter: 0f, arrivalTime: castAt);
        ai.Move(castAt + 0.3f, () => AiMove.ByRole((MainTank, dodge)), jitter: 0f, reaction: BotReaction.Prepared);
    }

    private static Vector2 Front(Vector3 garuda, float facing, float distance)
        => new(garuda.X + distance * float.Sin(facing), garuda.Z + distance * float.Cos(facing));

    private void OffTankAndCasterTakeTheMesohighs() => ai.Move(EyeOfTheStormHitAt + 0.1f, () => AiMove.ByRole(
        (OffTank, WestTether), (CasterDps, EastTether)), jitter: 0f, sprint: true, reaction: BotReaction.None);

    private void MainTankTakesDownburst() => ai.Move(MesohighAt - 2.5f, () => AiMove.ByRole((MainTank, FirstBait)), jitter: 0f, arrivalTime: DownburstAt - 0.4f);

    private void SpreadForFeatherRains() => ai.Move(FeatherRainAt - 1.4f, () => AiMove.ByRole(
        (MainTank, FirstBait + new Vector2(-4.5f, 0f)), (OffTank, WestTether + new Vector2(2f, 4f)), (CasterDps, EastTether + new Vector2(-2f, 4f)),
        (RegenHealer, Around(90)), (ShieldHealer, Around(130)), (MeleeDpsA, Around(170)), (MeleeDpsB, Around(210)), (PhysRangedDps, Around(250))),
        jitter: 0f, reaction: BotReaction.Prepared);

    private static Vector2 Around(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 4.5f);
        return PartyStack + new Vector2(p.X, p.Z);
    }

    private void RegroupSouthEast() => ai.Move(FeatherRainAt + 2f, () => AiMove.ByRole(
        Stack.Select(r => (r, new Vector2(1f, 5f))).Append((OffTank, new Vector2(1f, 5f))).Append((CasterDps, new Vector2(1f, 5f))).ToArray()));

    private void StepOutOfWickedWheelThenIntoIt()
    {
        ai.Move(WickedWheelAt + 0.1f, () => AiMove.All(new(1f, 5f)), arrivalTime: WickedWheelHitAt - 0.5f);
        ai.Move(WickedWheelHitAt + 0.1f, () => AiMove.All(new(GarudaLast.X + 1f, GarudaLast.Z + 2.5f)), jitter: 0.2f, reaction: BotReaction.Prepared);
    }
}
