using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Tests;

public class FruUltimateRelativityGuidanceCircleTests
{
    private const string Bait = "BaitYourHourglassLaser";
    private const int Directions = 16;

    [Test]
    public void EveryPointOfEveryGreenCircleIsSafeForTheWholeParty(
        [Values(0, 1)] int strat, [Values] RelativityAssignment assignment, [Values] bool clockwise)
    {
        for (var direction = 0; direction < Directions; direction++)
        {
            var circles = new HashSet<string>();
            var run = StandAtTheEdge(strat, assignment, clockwise, direction, circles, out var baitCentre, out var hourglass, out var reach);
            Assert.That(run.Passed, () => $"direction {direction}: {string.Join(", ", run.Deaths.Select(d => $"{d.Role} to {d.ActionId} at {d.Time:F2}"))} {run}");
            Assert.That(circles, Does.Contain(Bait).And.Contain("SaveYourReturnSpot").And.Contain("WaitInTheMiddleForFire"));
            Assert.That(Vector3.Distance(baitCentre, hourglass), Is.GreaterThan(reach), "the hourglass itself is inside the circle, so any laser direction would count");
        }
    }

    private static ScenarioRun StandAtTheEdge(int strat, RelativityAssignment assignment, bool clockwise, int direction, HashSet<string> circles,
        out Vector3 baitCentre, out Vector3 hourglass, out float reach)
    {
        var role = assignment < RelativityAssignment.ShortSupport ? PartyRole.MeleeDpsA : PartyRole.MainTank;
        var angle = direction * MathF.Tau / Directions;
        var outward = new Vector3(MathF.Sin(angle), 0f, MathF.Cos(angle));
        var (centre, glass, size) = (Vector3.Zero, Vector3.Zero, 0f);
        object? edged = null;
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), strat, direction + 1, new()
        {
            PlayerRole = role, Learn = true, WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (FruUltimateRelativityStateOverrides)o;
                (overrides.PracticeRole, overrides.PracticeAssignment) = (role, assignment);
                overrides.ClockwiseMask = clockwise ? 255 : 0;
                overrides.DpsIce = direction % 2 == 0;
            },
            Probe = p =>
            {
                if (p.World.Guidance is not { CurrentMove: { } step } guidance || p.World.Party.Player is not { } player) return;
                if (ReferenceEquals(step, edged) || Vector3.Distance(player.Position, step.Aim) > 0.1f) return;
                edged = step;
                circles.Add(step.Label);
                if (step.Label == Bait)
                {
                    var state = ((FruUltimateRelativityScenario)p.Game.ActiveScenario!).LastState!;
                    (centre, size) = (step.Aim, guidance.ReachFor(step));
                    glass = Enumerable.Range(0, 8).Select(state.Hourglass).MinBy(g => Vector3.Distance(g, step.Aim));
                }
                player.StopMoving();
                player.SetPosition(step.Aim + outward * guidance.ReachFor(step));
            },
        });
        (baitCentre, hourglass, reach) = (centre, glass, size);
        return run;
    }
}
