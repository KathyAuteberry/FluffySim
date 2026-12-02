using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using Scenario = AnoMech.Scenarios.Dmu.ForsakenNull.DmuForsakenNullScenario;
using State = AnoMech.Scenarios.Dmu.ForsakenNull.DmuForsakenNullState;

namespace AnoMech.Scenarios.Dmu.ForsakenNull;

public sealed class DmuForsakenNullAi : IScenarioAi<DmuForsakenNullState>
{
    public string Name => "Mana – Yan Flash";
    public string Group => "Mana";

    private const float IntercardinalStackRadius = 9.7f;
    private const float CardinalStackRadius = 10.5f;
    private const float AoeRadius = 8f;
    private const float AoeMargin = 1f;
    private const float PoolMargin = 1.5f;
    private const int StartOctant = 3;
    private const float FirstStepAfterStart = 0.4f;
    private const float StepSeconds = 1.1f;
    private const int MaxSteps = 4;

    private State state = null!;
    private int stackOctant = StartOctant;
    private readonly Queue<int> route = new();

    public void Run(State stateParam, SimWorld world)
    {
        state = stateParam;
        stackOctant = StartOctant;
        route.Clear();
        var ai = new AiManager(world);
        ai.Move(0.5f, () => AiMove.All(StackSpot(StartOctant)));
        for (var round = 0; round < State.Rounds; round++)
        {
            var r = round;
            for (var step = 0; step < MaxSteps; step++)
            {
                var first = step == 0;
                ai.Move(Scenario.RoundStarts[r] + FirstStepAfterStart + step * StepSeconds, () =>
                {
                    if (first) PlanRoundTheRing(r);
                    if (route.Count > 0) stackOctant = route.Dequeue();
                    return AiMove.All(StackSpot(stackOctant));
                }, sprint: true);
            }
        }
    }

    private void PlanRoundTheRing(int round)
    {
        route.Clear();
        var pooled = state.PoolsBefore(round).ToHashSet();
        bool Passable(int octant) => octant % 2 == 1 || !pooled.Contains(octant);
        var previous = new Dictionary<int, int> { [stackOctant] = stackOctant };
        var frontier = new Queue<int>([stackOctant]);
        int? goal = Safe(round, stackOctant) ? stackOctant : null;
        while (goal is null && frontier.Count > 0)
        {
            var at = frontier.Dequeue();
            foreach (var next in new[] { State.Octant(at + 1), State.Octant(at - 1) })
            {
                if (previous.ContainsKey(next) || !Passable(next)) continue;
                previous[next] = at;
                if (Safe(round, next)) { goal = next; break; }
                frontier.Enqueue(next);
            }
        }
        if (goal is not { } target) return;
        var path = new Stack<int>();
        for (var at = target; at != stackOctant; at = previous[at]) path.Push(at);
        foreach (var octant in path) route.Enqueue(octant);
    }

    private bool Safe(int round, int octant)
    {
        var at = StackSpot(octant);
        var forsaken = state.Spots[round] ?? Vector2.Zero;
        var grounds = state.Grounds[round].Select(State.Position);
        var pools = state.PoolsBefore(round).Concat(state.Grounds[round]).Select(State.Position);
        return Vector2.Distance(at, forsaken) >= AoeRadius + AoeMargin
               && grounds.All(g => Vector2.Distance(at, g) >= AoeRadius + AoeMargin)
               && pools.All(p => Vector2.Distance(at, p) >= Scenario.PoolRadius + PoolMargin);
    }

    private static Vector2 StackSpot(int octant)
    {
        var bearing = octant * MathF.PI / 4f;
        return new Vector2(MathF.Sin(bearing), -MathF.Cos(bearing)) * (octant % 2 == 0 ? CardinalStackRadius : IntercardinalStackRadius);
    }
}
