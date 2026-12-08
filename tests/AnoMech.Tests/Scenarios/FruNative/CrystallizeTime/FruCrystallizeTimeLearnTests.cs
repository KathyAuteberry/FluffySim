using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.CrystallizeTime;

namespace AnoMech.Tests;

public class FruCrystallizeTimeLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, FruCrystallizeTimeScenario Scenario) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null,
        System.Action<FruCrystallizeTimeStateOverrides>? overrides = null)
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
            Overrides = o => overrides?.Invoke((FruCrystallizeTimeStateOverrides)o),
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

    [TestCase(0)]
    [TestCase(1)]
    public void LearnModePausesOnlyWhenTheDebuffsAreHandedOut(int strat)
    {
        var pauses = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), strat, seed: 4, new()
        {
            Learn = true,
            PlayerRole = PartyRole.MeleeDpsB,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Game.LearnAssist?.AutoPaused == true && !pauses.Contains(p.Time)) pauses.Add(p.Time);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(pauses.Distinct().Select(t => MathF.Round(t, 1)).Distinct(),
            Is.EqualTo(new[] { MathF.Round(FruCrystallizeTimeState.DebuffsAt + LearnAssist.PauseDelay, 1) }));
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

    [TestCase(true)]
    [TestCase(false)]
    public void ARedIceWithNobodyNorthPreSprintsAndRunsNorthOnceTheDragonCleansesHer(bool slowNorthwest)
    {
        var (run, guidance, scenario) = Learn(0, seed: 71, PartyRole.CasterDps, overrides: o =>
        {
            o.PlayerDebuffs = [CrystallizeDebuff.RedIce];
            o.SlowNorthwest = slowNorthwest;
        });
        var state = scenario.LastState;
        var east = state.Holders(CrystallizeDebuff.RedIce).First() != PartyRole.CasterDps;

        Assert.That(run.Passed, run.ToString);
        var sprint = guidance!.Steps.SingleOrDefault(s => s.Kind == GuidanceKind.Action && s.ActionId == 3);
        var runNorth = guidance.Steps.SingleOrDefault(s => s.Label == "SprintNorthAlongYourSide");
        if (east != slowNorthwest)
        {
            Assert.That(sprint, Is.Null, Describe(guidance));
            Assert.That(runNorth, Is.Null, Describe(guidance));
            return;
        }
        Assert.That(sprint?.Grade, Is.EqualTo(StepGrade.OnTime), Describe(guidance));
        Assert.That(runNorth?.Grade, Is.EqualTo(StepGrade.OnTime), Describe(guidance));
        Assert.That(sprint!.Deadline, Is.LessThan(runNorth!.IssuedAt));
        Assert.That(runNorth.IssuedAt, Is.GreaterThan(25.5f));
        Assert.That(runNorth.Spot.Z, Is.LessThan(-17f));
    }

    [Test]
    public void ATankIsToldToPressItsFortyPercentBeforeTheStun()
    {
        var (_, guidance, _) = Learn(0, seed: 72, PartyRole.MainTank);
        var job = AnoMech.Core.Native.Interfaces.Natives.BattleCharas.LocalPlayer.ClassJob;
        var expected = AnoMech.Core.UserActions.TankMitigationPractice.ActionsForJob(job);
        Assume.That(expected, Is.Not.Empty, $"job {job}");
        var press = guidance!.Steps.SingleOrDefault(s => s.Kind == GuidanceKind.Action && s.ActionId == expected[0]);
        Assert.That(press?.Deadline, Is.LessThan(FruCrystallizeTimeState.StunAt + 0.1f), Describe(guidance));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
