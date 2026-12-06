using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.BlackHole;

namespace AnoMech.Tests;

public class DmuBlackHoleLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(DmuBlackHoleScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                guidance ??= p.World.Guidance;
                if (guidance is null) return;
                foreach (var action in guidance.OpenActions.ToList()) guidance.ActionUsed(action.ActionId);
            },
        });
        return (run, guidance);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance, Is.Not.Null);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(5), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void EveryInstructionHasADeadline(PartyRole seat)
    {
        var (_, guidance) = Learn(seed: 11 + (int)seat, seat);
        Assert.That(guidance!.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance, Is.Not.Null);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [Test]
    public void NormalPracticeRecordsNothing()
    {
        var sawGuidance = false;
        var run = ScenarioRun.Execute(typeof(DmuBlackHoleScenario), 0, 2, new()
        {
            StopAt = 30f,
            WriteArtifactsOnFailure = false,
            Probe = p => sawGuidance |= p.World.Guidance is not null,
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(sawGuidance, Is.False);
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
