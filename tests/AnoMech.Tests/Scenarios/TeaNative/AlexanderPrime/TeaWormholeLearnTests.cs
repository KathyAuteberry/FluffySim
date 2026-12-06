using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TeaNative.AlexanderPrime;

namespace AnoMech.Tests;

public class TeaWormholeLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, TeaAlexanderPrimeScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new TeaAlexanderPrimeScenario(P3Practice.Wormhole);
        var run = ScenarioRun.Execute(typeof(TeaAlexanderPrimeScenario), 0, seed, new()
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
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(5), Describe(guidance));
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
    public void OnlyTheWormholeEntryOffersLearnMode()
    {
        Assert.That(new TeaAlexanderPrimeScenario(P3Practice.Wormhole).SupportsLearnMode, Is.True);
        Assert.That(new TeaAlexanderPrimeScenario(P3Practice.Inception).SupportsLearnMode, Is.False);
        Assert.That(new TeaAlexanderPrimeScenario().SupportsLearnMode, Is.False);
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetNamesTheSeatsNumberAndItsHit(PartyRole seat)
    {
        var (_, _, scenario) = Learn(seed: 30 + (int)seat, seat);
        var number = scenario.LastState!.Numbers.ToList().IndexOf(seat) + 1;
        var row = scenario.LearnSheet!.Rows[0];
        Assert.That(row.Cells[1], Is.EqualTo($"Number {number}"));
        Assert.That(row.ResolvesAt, Is.EqualTo(TeaAlexanderPrimeLearnSheet.NumberHits[number - 1]));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
