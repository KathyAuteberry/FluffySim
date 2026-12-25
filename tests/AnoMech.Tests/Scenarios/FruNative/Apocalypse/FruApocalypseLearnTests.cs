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
    [TestCase(0, PartyRole.OffTank, new[] { 12.8f })]
    [TestCase(1, PartyRole.OffTank, new[] { 12.8f })]
    public void OnlyTheDarkWaterDebuffsPauseTheRun(int strat, PartyRole seat, float[] expected)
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

    private const string Bait = "TankBaitsDarkestDance", Sprint = "SprintForTheBait", Tuck = "TuckBehindTheBossForTheKnockback";
    private const byte Paladin = 19, Warrior = 21, DarkKnight = 32, Gunbreaker = 37;

    [Test]
    public void TheBaiterIsToldToSprintAndWhereToGoInEveryRotation([Values(0, 1)] int strat, [Values(0, 1, 2, 3)] int axis, [Values] bool clockwise,
        [Values(0, 37)] int water)
    {
        const float sprintSpeed = 7.8f;
        float? previewed = null, ordered = null, sprintShown = null, backShown = null;
        System.Numerics.Vector3? shownAt = null, orderedAt = null, stood = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
        {
            Learn = true,
            PlayerRole = PartyRole.OffTank,
            WriteArtifactsOnFailure = false,
            Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; x.WaterPermutation = water; },
            Probe = p =>
            {
                if (p.World.Guidance is not { } guidance) return;
                if (guidance.Upcoming.FirstOrDefault(s => s.Label == Bait) is { } plan) { previewed ??= p.Time; shownAt ??= plan.Spot; }
                if (guidance.OpenActions.Any(s => s.Label == Sprint)) sprintShown ??= p.Time;
                if (guidance.CurrentMove is { Label: Bait } step) { ordered ??= p.Time; orderedAt ??= step.Spot; }
                if (guidance.Upcoming.Any(s => s.Label == Tuck)) backShown ??= p.Time;
                if (p.Crossed(41.86f)) stood = p.World.Party.Player!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(previewed, Is.EqualTo(38.7f).Within(0.05f));
        Assert.That(sprintShown, Is.EqualTo(38.7f).Within(0.05f));
        Assert.That(ordered, Is.EqualTo(41.87f).Within(0.05f));
        Assert.That(backShown, Is.EqualTo(44.15f).Within(0.05f));
        Assert.That(orderedAt, Is.EqualTo(shownAt));
        Assert.That((shownAt!.Value - stood!.Value).Length(), Is.LessThan((44.1f - ordered!.Value) * sprintSpeed + PlayerGuidance.DefaultReachTolerance));
    }

    [TestCase(PartyRole.MainTank, Paladin, true)]
    [TestCase(PartyRole.MainTank, Warrior, false)]
    [TestCase(PartyRole.MainTank, DarkKnight, false)]
    [TestCase(PartyRole.MainTank, Gunbreaker, false)]
    [TestCase(PartyRole.OffTank, Paladin, true)]
    [TestCase(PartyRole.OffTank, Warrior, true)]
    [TestCase(PartyRole.OffTank, DarkKnight, true)]
    [TestCase(PartyRole.OffTank, Gunbreaker, true)]
    [TestCase(PartyRole.MeleeDpsA, (byte)22, false)]
    public void OnlyTheTankWhoBaitsGetsTheBaitHints(PartyRole seat, byte job, bool baits)
    {
        foreach (var strat in new[] { 0, 1 })
        {
            PlayerGuidance? guidance = null;
            var scenario = new FruApocalypseScenario();
            var previews = new System.Collections.Generic.HashSet<string>();
            var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 6, new()
            {
                Learn = true,
                PlayerRole = seat,
                ScenarioFactory = () => scenario,
                BeforeStart = (_, fake) => fake.BattleCharas.Player.ClassJob = job,
                WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    guidance ??= p.World.Guidance;
                    foreach (var step in p.World.Guidance?.Upcoming ?? []) previews.Add(step.Label);
                },
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(scenario.LastState!.BaitTank == seat, Is.EqualTo(baits));
            Assert.That(scenario.DanceTarget, Is.EqualTo(scenario.LastState.BaitTank));
            Assert.That(guidance!.Steps.Count(s => s.Label == Bait), Is.EqualTo(baits ? 1 : 0), Describe(guidance));
            Assert.That(guidance.Steps.Count(s => s.Label == Sprint), Is.EqualTo(baits ? 1 : 0), Describe(guidance));
            Assert.That(previews, Is.EquivalentTo(baits ? new[] { Bait, Tuck } : []));
            Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        }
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
