using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// A Learn Mode student who walks to every green circle but stands on its edge, always in the same direction.
internal static class LearnCircles
{
    public static IEnumerable<IScenario> Scenarios() => ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsLearnMode);

    // `reach` picks how far from a step's spot to stand; null stands on the drawn circle.
    public static ScenarioRun StandAtTheEdge(int scenario, int strat, PartyRole seat, int seed, float bearing,
        Func<GuidanceStep, float>? reach = null, Action<GuidanceStep, float>? stood = null, BotDifficulty difficulty = BotDifficulty.Easy)
    {
        var radians = bearing * MathF.PI / 180f;
        var outward = new Vector3(MathF.Sin(radians), 0f, MathF.Cos(radians));
        var lastPosition = Vector3.Zero;
        (GuidanceStep Step, Vector3 Aim)? edged = null;
        return ScenarioRun.Execute(Scenarios().ElementAt(scenario).GetType(), strat, seed, new()
        {
            ScenarioFactory = () => Scenarios().ElementAt(scenario),
            PlayerRole = seat, Learn = true, BotDifficulty = difficulty, WriteArtifactsOnFailure = false,
            StopWhen = p => p.World.Party.AllMembers().Any(m => m.Dead) || p.Game.Status == SessionStatus.RunningWithMistake,
            Probe = p =>
            {
                if (p.World.Guidance is not { CurrentMove: { Kind: GuidanceKind.Stand } step } guidance || p.World.Party.Player is not { } player) return;
                if (edged is { } done && ReferenceEquals(done.Step, step) && done.Aim == step.Aim) return;
                // A student still reacting would be moved to the edge and then walk off it again.
                if (p.World.BotMovement.Departures.Any(d => ReferenceEquals(d.Member, player) && d.DepartAt > p.World.Events.Elapsed)) return;
                var arrived = Vector3.Distance(player.Position, step.Aim) <= 0.1f && player.Position == lastPosition;
                lastPosition = player.Position;
                if (!arrived) return;
                edged = (step, step.Aim);
                stood?.Invoke(step, p.Time);
                var distance = reach?.Invoke(step) ?? guidance.ReachFor(step);
                if (distance <= 0f) return;
                player.StopMoving();
                player.SetPosition(step.Aim + outward * distance);
            },
        });
    }
}
