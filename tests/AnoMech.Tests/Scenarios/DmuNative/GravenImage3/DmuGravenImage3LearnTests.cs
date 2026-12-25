using System.Linq;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage3;

namespace AnoMech.Tests;

public class DmuGravenImage3LearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null, int strat = 0)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), strat, seed, new()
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

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => new[] { 0, 1, 2 }.SelectMany(strat => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat, strat })));

    [TestCase(1)]
    [TestCase(2)]
    public void TheStatueGazeTellsTheStudentWhereToFaceAndTheStudentFacesThere(int seed)
    {
        bool? right = null;
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, seed, new()
        {
            Learn = true,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(41.55f)) return;
                if (p.World.Guidance?.ActiveCues.FirstOrDefault(c => c.IsGaze) is { } cue && p.World.Party.Player is { } player)
                    right = cue.IsFacingRight(player.Placement());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(right, Is.True);
    }
}

