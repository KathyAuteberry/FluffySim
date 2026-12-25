using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.Apocalypse;

namespace AnoMech.Tests;

public class FruApocalypseLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, seed, new()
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

    [TestCaseSource(nameof(StratsSeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(int strat, PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(strat, seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(6), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [TestCase(0, PartyRole.MeleeDpsA, new[] { 12.8f })]
    [TestCase(1, PartyRole.MeleeDpsA, new[] { 12.8f })]
    [TestCase(0, PartyRole.OffTank, new[] { 12.8f, 38.65f })]
    [TestCase(1, PartyRole.OffTank, new[] { 12.8f, 38.65f })]
    public void DarkEruptionDoesNotPauseTheRunButIsStillOnTheSheet(int strat, PartyRole seat, float[] expected)
    {
        var pauses = new System.Collections.Generic.List<float>();
        LearnSheet? sheet = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 4, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                sheet ??= p.Game.ActiveScenario?.LearnSheet;
                if (p.Game.LearnAssist is not { AutoPaused: true } assist || pauses.Contains(p.Time)) return;
                pauses.Add(p.Time);
                Assert.That(assist.PausedForRows.Any(r => r.Cells[0] == "Dark Eruption"), Is.False);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(sheet!.Rows.Any(r => r.Cells[0] == "Dark Eruption"), Is.True);
        Assert.That(pauses, Is.EqualTo(expected.Select(t => t + LearnAssist.PauseDelay)).Within(0.05f));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(0, seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
