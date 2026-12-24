using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using Scenario = AnoMech.Scenarios.DmuNative.ForsakenNull.DmuForsakenNullScenario;
using State = AnoMech.Scenarios.DmuNative.ForsakenNull.DmuForsakenNullState;

namespace AnoMech.Scenarios.DmuNative.ForsakenNull;

public sealed class DmuForsakenNullAi : IScenarioAi<DmuForsakenNullState>
{
    public string Name => "Mana – Yan Flash";
    public string Group => "Mana";

    private const int North = 0, NorthEast = 1, East = 2, SouthEast = 3, South = 4, SouthWest = 5, West = 6, NorthWest = 7;
    private const float SeesMarkerAfter = 0.6f;
    private const float OutsideTheCentreHole = 9.5f;
    private const float RoundTheCentreSeconds = 1.2f;

    public void Run(State state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, () => StackInTheGap(NorthEast));
        MoveOnMarker(ai, 0, East, SouthEast);
        MoveOnMarker(ai, 1, South, SouthWest);
        MoveOnMarker(ai, 2, West, NorthWest);
        var last = GapBesideTheSafeCardinal(state);
        MoveOnMarker(ai, 3, last == NorthEast ? North : West, last);
    }

    private static void MoveOnMarker(AiManager ai, int round, int past, int gap)
    {
        var seen = Scenario.RoundStarts[round] + SeesMarkerAfter;
        ai.Move(seen, () => AiMove.All(Vector2.Normalize(State.Position(past)) * OutsideTheCentreHole), sprint: true, reaction: BotReaction.Tight);
        ai.Move(seen + RoundTheCentreSeconds, () => StackInTheGap(gap), sprint: true);
    }

    private static int GapBesideTheSafeCardinal(State state)
    {
        var last = State.Rounds - 1;
        if (state.HoledBefore(last, North)) return SouthWest;
        if (state.HoledBefore(last, West)) return NorthEast;
        return state.SafeCardinal is North or East ? NorthEast : SouthWest;
    }

    private static IAiMove StackInTheGap(int intercardinal) => AiMove.All(State.Gap(intercardinal));
}
