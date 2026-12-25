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

    [TestCase(PartyRole.MeleeDpsA, 4)]
    [TestCase(PartyRole.CasterDps, 5)]
    [TestCase(PartyRole.RegenHealer, 6)]
    public void TheImplosionDodgesAndTheSlapAfterThemShowFromTheFirstOrder(PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(seed, seat);
        Assert.That(run.Passed, run.ToString);
        var late = guidance!.Steps.Where(s => s.Label is "DodgeImplosion" || s.Label == "DodgeSlap" && s.Deadline > 120f).ToList();
        Assert.That(late, Has.Count.EqualTo(3), Describe(guidance));
        Assert.That(late.Select(s => s.IssuedAt), Is.All.LessThan(117.2f), Describe(guidance));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void TheInvulnTankIsWarnedAboutFiveSecondsAhead(int seed)
    {
        var (_, guidance) = Learn(seed, PartyRole.OffTank);
        var invuln = guidance!.Steps.First(s => s.Kind == GuidanceKind.Action);
        Assert.That(invuln.IssuedAt, Is.LessThan(38f), Describe(guidance));
        Assert.That(invuln.Deadline, Is.EqualTo(42.63f).Within(0.01f));
    }

    [TestCase(PartyRole.MainTank, 7)]
    [TestCase(PartyRole.OffTank, 8)]
    public void TheSharedThunderAsksEachTankForRampartTheSecondaryAndAShortMitigation(PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(seed, seat);
        Assert.That(run.Passed, run.ToString);
        var mits = guidance!.Steps.Where(s => s.Kind == GuidanceKind.Action && s.Deadline > 75f).ToList();
        var labels = mits.Select(s => s.Label).ToList();
        Assert.That(labels, Does.Contain("RampartForSharedThunder").And.Contain("SecondaryMitigationForSharedThunder").And.Contain("ShortMitigationForSharedThunder"), Describe(guidance));
        Assert.That(labels.Any(l => l.Contains("Reprisal")), Is.False, Describe(guidance));
        Assert.That(mits.Single(s => s.Label == "RampartForSharedThunder").Deadline, Is.LessThan(83.94f - 3f));
        Assert.That(mits.Single(s => s.Label == "ShortMitigationForSharedThunder").Deadline,
            seat == PartyRole.MainTank ? Is.LessThan(83.94f) : Is.InRange(83.94f, 86.94f));
        Assert.That(mits.Select(s => s.Grade), Is.All.EqualTo(StepGrade.OnTime), Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void ATetherIsNeverAimedAtItsBlackHole(PartyRole seat)
    {
        var closest = float.MaxValue;
        ScenarioRun.Execute(typeof(DmuBlackHoleScenario), 0, 20 + (int)seat, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.World.Guidance?.CurrentMove is not { Kind: GuidanceKind.Tether, Reached: false } step || step.Tether?.A is not { } hole) return;
                closest = System.Math.Min(closest, new System.Numerics.Vector2(step.Aim.X - hole.Position.X, step.Aim.Z - hole.Position.Z).Length());
            },
        });
        Assert.That(closest, Is.GreaterThan(2.5f));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
