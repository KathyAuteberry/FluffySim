using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DsrNative.Nidhogg;

namespace AnoMech.Tests;

public class DsrNidhoggLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, DsrNidhoggScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new DsrNidhoggScenario();
        var run = ScenarioRun.Execute(typeof(DsrNidhoggScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            ScenarioFactory = () => scenario,
            Probe = p => guidance ??= p.World.Guidance,
        });
        return (run, guidance, scenario);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(8), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Label is "Move" or "AiMove" or "Order"), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance, _) = Learn(seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetShowsTheNumberAndArrowUntilTheDive(PartyRole seat)
    {
        var (_, _, scenario) = Learn(seed: 30 + (int)seat, seat);
        var state = scenario.LastState!;
        var rows = scenario.LearnSheet!.Rows;
        var dive = DsrNidhoggLearnSheet.DiveTimes[state.Lines[seat] - 1];

        Assert.That(rows.Take(2).Select(r => r.ResolvesAt), Is.All.EqualTo(dive));
        Assert.That(rows[0].Cells[1], Is.EqualTo($"Number {state.Lines[seat]}"));
        Assert.That(rows, Has.Count.EqualTo(state.SoulTetherTargets.Contains(seat) ? 3 : 2));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
