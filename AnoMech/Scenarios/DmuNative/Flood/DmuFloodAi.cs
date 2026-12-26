using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

using AnoMech.Scenarios.Umad;
namespace AnoMech.Scenarios.DmuNative.Flood;

// Stacks near the boss in a cardinal quadrant and rotates 90 deg after every tick's resolve, in
// one direction for the whole sequence. Addresses every slot; MoveTo no-ops for a real human
// outside debug-bot control.
public sealed class DmuFloodAi : IScenarioAi<DmuFloodState>
{
    public string Name => "Mana – Rotate";
    public string Group => "Mana";

    private const float ArriveBeforeFirstWave = 0.5f;
    private const float MoveSpeed = 8.3f;
    private const float QuadrantRadius = 4.0f;
    private const float ClumpRadius = 1.2f;    // spread within the quadrant so bots don't overlap

    // Just after the hit, never on the same instant: an equal timestamp fires in insertion
    // order, and the AI's events are added before the scenario's own resolve.
    private const float DepartAfterResolve = 0.1f;

    // Cardinal quadrant centres: 0=N, 1=E, 2=S, 3=W (local coords, +X east/+Z south).
    private static readonly Vector3[] Quadrants =
    [
        new(0f, 0f, -QuadrantRadius), // N
        new(QuadrantRadius, 0f, 0f),  // E
        new(0f, 0f, QuadrantRadius),  // S
        new(-QuadrantRadius, 0f, 0f), // W
    ];

    public void Run(DmuFloodState state, SimWorld world)
    {
        var firstWave = DmuFloodScenario.FirstTelegraphAt + DmuFloodScenario.ResolveDelayAfterTelegraph;
        new AiManager(world, BotReaction.Read).Move(DmuFloodScenario.FirstTelegraphAt, () => ClumpAt(QuadrantAt(state, 0)), jitter: 0f,
            arrivalTime: firstWave - ArriveBeforeFirstWave);

        for (var tick = 1; tick < DmuFloodScenario.TickCount; tick++)
        {
            var quadrant = QuadrantAt(state, tick);
            if (quadrant == QuadrantAt(state, tick - 1)) continue;

            var previousResolve = DmuFloodScenario.FirstTelegraphAt
                + (tick - 1) * DmuFloodScenario.TelegraphStagger
                + DmuFloodScenario.ResolveDelayAfterTelegraph;
            world.Events.Add(previousResolve + DepartAfterResolve, () => MoveToQuadrant(world, quadrant));
        }
    }

    // Ticks 0 and 1 share a quadrant: the tick-1-safe cardinal is always also tick-2-safe (see
    // DmuFloodState); rotation starts from tick 2.
    private static int QuadrantAt(DmuFloodState state, int tick)
    {
        var rotations = Math.Max(0, tick - 1);
        var step = state.RotationClockwise ? rotations : -rotations;
        return ((state.StartQuadrant + step) % 4 + 4) % 4;
    }

    private static void MoveToQuadrant(SimWorld world, int quadrant)
    {
        for (var slot = 0; slot < 8; slot++)
        {
            var bot = world.Party.Get(slot);
            if (bot is null || !bot.IsAlive()) continue;
            world.BotMovement.Move(bot, ClumpSpot(quadrant, slot), speed: MoveSpeed, reaction: BotReaction.Quick);
        }
    }

    private static IAiMove ClumpAt(int quadrant)
        => AiMove.Create(Enumerable.Range(0, 8)
            .Select(slot => ClumpSpot(quadrant, slot))
            .Select(spot => (Vector2?)new Vector2(spot.X, spot.Z))
            .ToArray()).NaturalOrder();

    private static Vector3 ClumpSpot(int quadrant, int slot)
    {
        var angle = slot * MathF.PI / 4f;
        return Quadrants[quadrant] + new Vector3(MathF.Sin(angle) * ClumpRadius, 0f, MathF.Cos(angle) * ClumpRadius);
    }
}
