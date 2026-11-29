using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.CrimsonCyclone2.UwuCrimsonCyclone2Scenario;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone2;

public sealed class UwuCrimsonCyclone2Ai : IScenarioAi<UwuCrimsonCyclone2State>
{
    public string Name => "Elemental";
    public string Group => "Elemental";

    public static readonly int[] ReverseZ = [2, 3, 1, 0];
    private const float Radius = 16.5f;
    private const float WaitAhead = 40f;

    private AiManager ai = null!;
    private UwuCrimsonCyclone2State state = null!;

    public void Run(UwuCrimsonCyclone2State stateParam, SimWorld world)
    {
        state = stateParam;
        state.NailKillOrder = ReverseZ;
        ai = new AiManager(world);
        WaitBesideTheBlueIfritsLine();
        RunAntiClockwiseOppositeTheBlueIfritOnceItHasDashed();
    }

    private float PartyEnd => state.DashBearings[0] + 180f;

    private static Vector2 Spot(float bearing)
    {
        var p = UwuSpawn.Polar(bearing, Radius);
        return new Vector2(p.X, p.Z);
    }

    private void WaitBesideTheBlueIfritsLine() => ai.Move(0f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, Spot(PartyEnd + WaitAhead + (r == state.SearingWindHealer ? 180f : 0f)))).ToArray()),
        jitter: 0.2f, arrivalTime: IfritsAppearAt);

    private void RunAntiClockwiseOppositeTheBlueIfritOnceItHasDashed() => ai.Move(DashAt[0] + DashResolves + 0.1f, () => AiMove.ByRole(
        PerRole.All.Select(r => (r, Spot(PartyEnd + (r == state.SearingWindHealer ? 180f : 0f)))).ToArray()), jitter: 0.2f);
}
