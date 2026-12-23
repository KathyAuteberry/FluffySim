using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TopNative.OversampledWaveCannon;

namespace AnoMech.Tests;

public class TopOversampledWaveCannonLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, TopOversampledWaveCannonScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new TopOversampledWaveCannonScenario();
        var run = ScenarioRun.Execute(typeof(TopOversampledWaveCannonScenario), 0, seed, new()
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
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(2), Describe(guidance));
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

    [TestCaseSource(nameof(AllSeats))]
    public void MonitorsAreToldWhichWayToFace(PartyRole seat)
    {
        var (_, guidance, scenario) = Learn(seed: 30 + (int)seat, seat);
        var step = guidance!.Steps.Single(s => s.Label == "TakeYourAstohSpot");
        var text = GuidanceText.Describe(step, guidance.Texts, _ => "");
        var monitor = scenario.LastState!.Monitors.Contains(seat);

        Assert.That(text, monitor ? Does.StartWith("Monitor:").And.Contains(" and face ") : Does.Contain("one monitor shot"));
        Assert.That(scenario.LearnSheet!.Rows[0].Cells[1], monitor ? Does.StartWith("Monitor") : Is.EqualTo("None"));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheDebuffsPauseTheRunOnce(PartyRole seat)
    {
        var pauses = new HashSet<float>();
        var rows = 0;
        ScenarioRun.Execute(typeof(TopOversampledWaveCannonScenario), 0, 40 + (int)seat, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Game.LearnAssist is not { AutoPaused: true } assist) return;
                pauses.Add(p.Time);
                rows = assist.PausedForRows.Count;
            },
        });
        Assert.That(pauses, Has.Count.EqualTo(1));
        Assert.That(rows, Is.EqualTo(2));
    }

    // Turns the monitor seat by `degrees` off the taught facing just before the shots.
    private static (PlayerGuidance Guidance, bool Cued) TurnedBy(PartyRole seat, int seed, float degrees)
    {
        PlayerGuidance? guidance = null;
        var cued = false;
        ScenarioRun.Execute(typeof(TopOversampledWaveCannonScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((TopOversampledWaveCannonStateOverrides)o).Monitor.Set(seat, true),
            Probe = p =>
            {
                guidance ??= p.World.Guidance;
                if (!p.Crossed(TopOversampledWaveCannonScenario.WaveCannonCast + 9f)) return;
                cued = guidance!.ActiveCues.Any(c => c.Kind == CueKind.Face);
                var player = p.World.Party.Player!;
                player.SetRotation(player.Rotation + degrees * MathF.PI / 180f);
            },
        });
        return (guidance!, cued);
    }

    [Test]
    public void AMonitorFacingTheTaughtWayPasses([ValueSource(nameof(AllSeats))] PartyRole seat, [Values(1, 2, 3, 4)] int seed)
    {
        var (guidance, cued) = TurnedBy(seat, seed, 0f);
        var step = guidance.Steps.Single(s => s.Label == "FaceYourMonitor");
        Assert.That(cued, Is.True);
        Assert.That(step.Grade, Is.EqualTo(StepGrade.OnTime), Describe(guidance));
        Assert.That(GuidanceText.Describe(step, guidance.Texts, _ => ""), Does.Match("^Monitor on your (left|right): face [NESW]+ to cover "));
    }

    [Test]
    public void AMonitorFacingTheWrongWayIsNotApproved([ValueSource(nameof(AllSeats))] PartyRole seat, [Values(1, 2, 3, 4)] int seed,
        [Values(90f, -90f, 180f)] float degrees)
    {
        var (guidance, _) = TurnedBy(seat, seed, degrees);
        Assert.That(guidance.Steps.Single(s => s.Label == "FaceYourMonitor").Grade, Is.EqualTo(StepGrade.WrongFacing), Describe(guidance));
    }

    [Test]
    public void OnlyMonitorsAreToldToFace([ValueSource(nameof(AllSeats))] PartyRole seat)
    {
        var (_, guidance, scenario) = Learn(seed: 60 + (int)seat, seat);
        var monitor = scenario.LastState!.Monitors.Contains(seat);
        Assert.That(guidance!.Steps.Count(s => s.Label == "FaceYourMonitor"), Is.EqualTo(monitor ? 1 : 0));
        Assert.That(guidance.Cues, monitor ? Has.Count.EqualTo(1) : Is.Empty);
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
