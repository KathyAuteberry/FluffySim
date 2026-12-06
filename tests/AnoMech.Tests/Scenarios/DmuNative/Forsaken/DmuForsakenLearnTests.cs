using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.Forsaken;

namespace AnoMech.Tests;

public class DmuForsakenLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, DmuForsakenScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new DmuForsakenScenario();
        var run = ScenarioRun.Execute(typeof(DmuForsakenScenario), 0, seed, new()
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
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Where(s => s.Label == "BaitAllThingsEnding").Select(guidance.ReachFor), Is.All.EqualTo(PlayerGuidance.DefaultReachTolerance));
        Assert.That(guidance.Steps.Where(s => s.Label == "TowerSpots").Select(guidance.ReachFor), Is.All.EqualTo(0.5f));
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(8), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance, _) = Learn(seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [Test]
    public void TheSheetListsKefkasFourEndsInOrder()
    {
        var (_, _, scenario) = Learn(seed: 9);
        var state = scenario.LastState!;
        var sheet = scenario.LearnSheet!;
        Assert.That(sheet.Rows, Has.Count.EqualTo(4));
        Assert.That(sheet.Rows.Select(r => r.ResolvesAt), Is.Ordered);
        for (var i = 0; i < 4; i++)
            Assert.That(sheet.Rows[i].Cells[1], Is.EqualTo(state.EndAttacks[i] == EndAttack.FuturesEnd ? "Future's End" : "Past's End"));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
