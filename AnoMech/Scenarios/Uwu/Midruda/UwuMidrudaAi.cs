using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.Midruda.UwuMidrudaScenario;

namespace AnoMech.Scenarios.Uwu.Midruda;

public sealed class UwuMidrudaAi : IScenarioAi<UwuMidrudaState>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    private static readonly Vector2 SouthBait = new(0f, 9.5f);
    private static readonly Vector2 SouthEastStack = new(7.3f, 7.3f);
    private static readonly Vector2 MainTankOnGaruda = new(0f, -2.5f);
    private static readonly int[] MainTankOrder = [0, 270, 180];
    private static readonly int[] OffTankOrder = [90, 180, 270];
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private AiManager ai = null!;
    private UwuMidrudaState state = null!;

    public void Run(UwuMidrudaState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        BaitTheFirstFeatherRainsSouth();
        DodgeIntoTheSouthEastStack();
        TanksInterceptTheirSisters();
        EveryoneToTheCentreAfterWickedWheel();
        SpreadNorthWestForTheSisterFeatherRains();
    }

    private void BaitTheFirstFeatherRainsSouth() => ai.Move(0f, () => AiMove.ByRole(
        NonTanks.Select(r => (r, SouthBait)).Append((OffTank, SouthBait)).Append((MainTank, MainTankOnGaruda)).ToArray()),
        arrivalTime: FirstFeatherRainAt - 1f);

    private void DodgeIntoTheSouthEastStack() => ai.Move(FirstFeatherRainAt + 0.04f, () => AiMove.ByRole(
        NonTanks.Select(r => (r, SouthEastStack)).Append((OffTank, SouthEastStack)).Append((MainTank, new Vector2(4f, -3f))).ToArray()),
        jitter: 0.2f);

    private void TanksInterceptTheirSisters() => ai.Move(WickedWheelAt + 0.05f, () => AiMove.ByRole(
        (MainTank, InterceptFor(FirstSister(MainTankOrder))), (OffTank, InterceptFor(FirstSister(OffTankOrder)))), jitter: 0f, arrivalTime: MistralSongAt - 0.3f);

    private int FirstSister(int[] order) => order.First(b => b == state.Sisters.Chirada || b == state.Sisters.Suparna);

    private static Vector2 InterceptFor(int sisterBearing)
    {
        var sister = SisterSpot(sisterBearing);
        var towards = Vector2.Normalize(new Vector2(sister.X, sister.Z) - SouthEastStack);
        var spot = SouthEastStack + 2f * towards;
        return spot.Length() < 9.3f ? Vector2.Normalize(spot) * 9.3f : spot;
    }

    private void EveryoneToTheCentreAfterWickedWheel() => ai.Move(WickedWheelHitAt + 0.1f, () => AiMove.All(Vector2.Zero), jitter: 0.2f);

    private void SpreadNorthWestForTheSisterFeatherRains() => ai.Move(SecondFeatherRainAt + 0.04f, () => AiMove.ByRole(
        PerRole.All.Select((r, i) => (r, Around(220f + 17f * i))).ToArray()), jitter: 0f);

    private static Vector2 Around(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, 4.5f);
        return new Vector2(p.X, p.Z);
    }
}
