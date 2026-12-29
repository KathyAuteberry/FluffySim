using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage1;

namespace AnoMech.Tests;

public class DmuGravenImage1LearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null, int strat = 0)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(DmuGravenImage1Scenario), strat, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            Probe = p => guidance ??= p.World.Guidance,
        });
        return (run, guidance);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed, int strat)
    {
        var (run, guidance) = Learn(seed, seat, strat: strat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(2), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheTowerCircleFillsTheTowerUnlessAnotherOneOverlapsIt(PartyRole seat)
    {
        var reaches = new System.Collections.Generic.List<float>();
        for (var seed = 0; seed < 100 && (seed < 12 || reaches.Max() < 3f); seed++)
        {
            var run = ScenarioRun.Execute(typeof(DmuGravenImage1Scenario), 0, seed, new()
            {
                Learn = true, PlayerRole = seat, StopAt = 46.5f, WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    if (!p.Crossed(43.5f)) return;
                    var beamed = ((DmuGravenImage1Scenario)p.Game.ActiveScenario!).LastState!.WaveCannonTargets;
                    var step = p.World.Guidance!.CurrentMove!;
                    if (beamed.Contains(seat))
                    {
                        Assert.That(step.Label, Is.EqualTo("ClearTheTowers"));
                        return;
                    }
                    var gap = DmuGravenImage1Ai.Line.Where(l => beamed.Contains(l.Role)).Select(l => System.MathF.Abs(l.X - step.Spot.X)).Order().ElementAt(1);
                    var reach = p.World.Guidance.ReachFor(step);
                    reaches.Add(reach);
                    Assert.That(reach, Is.EqualTo(gap < 7f ? 0.6f : 3f));
                    Assert.That(gap - reach, Is.GreaterThan(4.3f));
                },
            });
            Assert.That(run.Failure, Is.Null, run.ToString);
        }
        Assert.That(reaches.Max(), Is.EqualTo(3f));
    }

    [Test, Combinatorial]
    public void StandingOnTheEdgeOfTheTowerCircleSoaksIt([ValueSource(nameof(AllSeats))] PartyRole seat, [Values(0f, 90f, 180f, 270f)] float bearing, [Values(1, 2, 3, 4)] int seed)
    {
        var scenario = LearnCircles.Scenarios().ToList().FindIndex(s => s is DmuGravenImage1Scenario);
        var run = LearnCircles.StandAtTheEdge(scenario, 0, seat, seed, bearing);
        Assert.That(run.Deaths, Is.Empty, run.ToString);
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat, strat })));
}
