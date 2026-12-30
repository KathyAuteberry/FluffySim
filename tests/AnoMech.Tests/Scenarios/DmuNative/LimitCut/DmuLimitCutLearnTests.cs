using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.LimitCut;
using AnoMech.Scenarios.Umad.P3BlackHole;

namespace AnoMech.Tests;

public class DmuLimitCutLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null, ThunderIIIAssignment plan = ThunderIIIAssignment.ShareMtFirst)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), strat, seed, new()
        {
            Learn = true,
            Overrides = o => ((DmuLimitCutStateOverrides)o).ThunderPlan = plan,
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
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(StratsSeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(int strat, PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(strat, seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(4), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void EverySeatStartsInsideItsFirstCircle(PartyRole seat)
    {
        for (var seed = 0; seed < 8; seed++)
        {
            PlayerGuidance? guidance = null;
            ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
            {
                Learn = true, PlayerRole = seat, StopAt = 4.6f, Takeovers = [new Takeover(0f, null)], WriteArtifactsOnFailure = false,
                Probe = p => guidance ??= p.World.Guidance,
            });
            var first = guidance!.Steps[0];
            Assert.That((first.Label, first.Grade), Is.EqualTo(("StackAtBosses", StepGrade.OnTime)), Describe(guidance));
        }
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(0, seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [TestCase(PartyRole.MainTank, 38.57f)]
    [TestCase(PartyRole.OffTank, 55.75f)]
    public void AnInvulnPlanWarnsTheTankSecondsBeforeTheHit(PartyRole seat, float hit)
    {
        var (_, guidance) = Learn(0, seed: 1, seat, plan: ThunderIIIAssignment.MtInvulnsBoth);
        var warnings = guidance!.Steps.Where(s => s.Label == "ExpectInvulnIfThePlanSaysSo").ToList();

        Assert.That(warnings, Has.Count.EqualTo(1), Describe(guidance));
        Assert.That(warnings[0].IssuedAt, Is.EqualTo(hit - 5f).Within(0.1f), Describe(guidance));
        Assert.That(warnings[0].Deadline, Is.LessThan(hit), Describe(guidance));
    }

    [TestCase(PartyRole.MainTank, 7, 38.57f)]
    [TestCase(PartyRole.OffTank, 8, 41.6f)]
    public void EachSharedThunderTankIsAskedForARampartThatLastsIntoTheNextSet(PartyRole seat, int seed, float hit)
    {
        var (run, guidance) = Learn(0, seed, seat);
        Assert.That(run.Passed, run.ToString);
        var mits = guidance!.Steps.Where(s => s.Kind == GuidanceKind.Action).ToList();
        var rampart = mits.Single(s => s.Label == "RampartThroughBothThunderSets");
        Assert.That(rampart.Deadline, Is.InRange(hit - 1f, hit), Describe(guidance));
        Assert.That(rampart.IssuedAt, Is.GreaterThanOrEqualTo(hit + 17.2f - 20f - 0.05f), Describe(guidance));
        Assert.That(mits.Select(s => s.Label), Does.Contain("ShortMitigationForSharedThunder").And.Contain("SecondaryMitigationForSharedThunder"), Describe(guidance));
        var reprisal = mits.Single(s => s.Label == "ReprisalForSharedThunder");
        Assert.That(reprisal.Deadline, seat == PartyRole.OffTank ? Is.LessThan(41.6f) : Is.InRange(50f, 55.75f), Describe(guidance));
        Assert.That(mits.Select(s => s.Grade), Is.All.EqualTo(StepGrade.OnTime), Describe(guidance));
    }

    [TestCase(PartyRole.MainTank, 7, 55.75f)]
    [TestCase(PartyRole.OffTank, 8, 58.78f)]
    public void TheNextSharedSetAsksEachTankForItsFortyPercent(PartyRole seat, int seed, float hit)
    {
        var (run, guidance) = Learn(0, seed, seat);
        Assert.That(run.Passed, run.ToString);
        var big = guidance!.Steps.Single(s => s.Label == "BigMitigationForTheNextThunder");
        Assert.That(big.Deadline, Is.EqualTo(hit - 3f).Within(0.05f), Describe(guidance));
        Assert.That(guidance.Steps.Count(s => s.Label == "RampartThroughBothThunderSets"), Is.EqualTo(1), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Kind == GuidanceKind.Action).Select(s => s.Grade), Is.All.EqualTo(StepGrade.OnTime), Describe(guidance));
    }

    [TestCase(PartyRole.MainTank, true)]
    [TestCase(PartyRole.OffTank, true)]
    [TestCase(PartyRole.MeleeDpsA, false)]
    public void ATankSeatIsAskedForLimitBreakThreeBeforeTheCyclones(PartyRole seat, bool asked)
    {
        var (run, guidance) = Learn(0, 9, seat);
        Assert.That(run.Passed, run.ToString);
        var steps = guidance!.Steps.Where(s => s.Label == "LimitBreakForTheCyclones").ToList();
        Assert.That(steps, Has.Count.EqualTo(asked ? 1 : 0), Describe(guidance));
        Assert.That(steps.Select(s => s.Grade), Is.All.EqualTo(StepGrade.OnTime), Describe(guidance));
    }

    [TestCase(PartyRole.MainTank)]
    [TestCase(PartyRole.OffTank)]
    public void ATankSeesTheFacingWellBeforeLimitBreakIsAskedFor(PartyRole seat)
    {
        var (_, guidance) = Learn(0, 9, seat);
        var gaze = guidance!.Cues.Single(c => c.IsGaze);
        var limitBreak = guidance.Steps.Single(s => s.Label == "LimitBreakForTheCyclones");
        Assert.That(limitBreak.IssuedAt - gaze.ShownAt, Is.GreaterThan(2.5f), Describe(guidance));
        Assert.That(gaze.ResolvesAt, Is.EqualTo(16.13f).Within(0.05f));
    }

    [Test]
    public void TheTankLimitBreakCoversTheCyclonesFromTheMomentItIsAskedFor()
    {
        var pressed = false;
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, 9, new()
        {
            Learn = true, PlayerRole = PartyRole.MainTank, StopAt = 21.5f, WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (pressed || p.World.Guidance is not { } guidance || guidance.OpenActions.All(a => a.Label != "LimitBreakForTheCyclones")) return;
                pressed = p.World.Party.UseLimitBreak(PartyRole.MainTank);
            },
        });
        Assert.That(pressed);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheWindFacingIsShownThreeSecondsBeforeVacuumWaveAndGoesWithIt()
    {
        var (_, guidance) = Learn(0, 9, PartyRole.CasterDps);
        var gaze = guidance!.Cues.Single(c => c.IsGaze);
        Assert.That(gaze.ResolvesAt - gaze.ShownAt, Is.EqualTo(3f).Within(0.1f));
        Assert.That(gaze.ResolvesAt, Is.EqualTo(16.13f).Within(0.05f));
    }

    [Test, Combinatorial]
    public void ExdeathStaysAtTheEdgeForAllFourThunders([Values(false, true)] bool mainTankOnChaos, [Values(1, 2, 3, 4, 5, 6)] int seed)
    {
        System.Numerics.Vector3? first = null;
        var strayed = 0f;
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
        {
            Overrides = o => ((DmuLimitCutStateOverrides)o).MainTankOnChaos = mainTankOnChaos,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!new[] { 38.57f, 41.6f, 55.75f, 58.78f }.Any(p.Crossed)) return;
                var exdeath = ((DmuLimitCutScenario)p.Game.ActiveScenario!).LastState!.Objects.Exdeath!.Position;
                first ??= exdeath;
                strayed = System.MathF.Max(strayed, System.Numerics.Vector3.Distance(first.Value, exdeath));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(first!.Value.Length(), Is.GreaterThan(12f));
        Assert.That(strayed, Is.LessThan(3f));
    }

    [Test, Combinatorial]
    public void AMainTankMayStillWalkExdeathElsewhereBetweenTheThunders([Values(-12f, 0f, 12f)] float x, [Values(-12f, 0f, 12f)] float z, [Values(1, 2, 3)] int seed)
    {
        PlayerGuidance? guidance = null;
        var walked = 0f;
        var target = new System.Numerics.Vector3(x, 0f, z);
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
        {
            Learn = true, PlayerRole = PartyRole.MainTank, WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(46.7f, null)],
            Probe = p =>
            {
                guidance ??= p.World.Guidance;
                if (p.Time is > 46.8f and < 50.6f)
                {
                    var player = p.World.Party.Player!;
                    var left = target - player.Position with { Y = 0f };
                    var step = System.MathF.Min(6f * ScenarioRun.FrameSeconds, left.Length());
                    if (step < 0.01f) return;
                    player.SetPosition(player.Position + System.Numerics.Vector3.Normalize(left) * step);
                    walked += step;
                }
                if (p.Crossed(55.9f)) AnoMech.Core.SimObjects.DebugBotControl.Enabled = true;
            },
        });
        Assert.That(walked, Is.GreaterThan(2f));
        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Steps.Where(s => s.IsMove && s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
