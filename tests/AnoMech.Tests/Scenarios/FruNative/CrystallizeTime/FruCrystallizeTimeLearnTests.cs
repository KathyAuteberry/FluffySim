using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.CrystallizeTime;

namespace AnoMech.Tests;

public class FruCrystallizeTimeLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, FruCrystallizeTimeScenario Scenario) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new FruCrystallizeTimeScenario();
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), strat, seed, new()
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

    [TestCaseSource(nameof(StratsSeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(int strat, PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(strat, seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(4), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance, _) = Learn(0, seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetListsTheSeatsDebuffCleanseAndReturnInResolveOrder(PartyRole seat)
    {
        var (_, _, scenario) = Learn(0, seed: 30 + (int)seat, seat);
        var sheet = scenario.LearnSheet!;
        var debuff = scenario.LastState.Debuff(seat);

        Assert.That(sheet.Rows, Has.Count.EqualTo(4));
        Assert.That(sheet.Rows.Select(r => r.ResolvesAt), Is.Ordered);
        Assert.That(sheet.Rows, Has.All.Matches<LearnSheetRow>(r => r.GivenAt < r.ResolvesAt && r.Cells.Count == sheet.Columns.Count));
        Assert.That(sheet.Rows.Single(r => r.Cells[0] == "Cleanse").Cells[1],
            Is.EqualTo(FruCrystallizeTimeState.IsRed(debuff) ? "Wyrmclaw" : "Wyrmfang"));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
