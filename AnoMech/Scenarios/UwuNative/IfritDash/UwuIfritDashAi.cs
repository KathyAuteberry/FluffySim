using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UwuNative.IfritDash.UwuIfritDashScenario;

namespace AnoMech.Scenarios.UwuNative.IfritDash;

public sealed class UwuIfritDashAi : IScenarioAi<UwuIfritDashState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private AiManager ai = null!;

    public void Run(UwuIfritDashState state, SimWorld world)
    {
        ai = new AiManager(world, BotReaction.Read);
        WaitInTheMiddle();
        SprintToTheFreeCardinal(state);
    }

    private void WaitInTheMiddle() => ai.Move(0f, () => AiMove.All(Vector2.Zero));

    private void SprintToTheFreeCardinal(UwuIfritDashState state)
    {
        var safe = UwuSpawn.Polar(state.SafeBearing, 17f);
        ai.Move(RadiantPlumeAt + 0.5f, () => AiMove.All(new Vector2(safe.X, safe.Z)), jitter: 0.3f, sprint: true, reaction: BotReaction.Tight);
    }
}
