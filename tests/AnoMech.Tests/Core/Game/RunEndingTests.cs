#pragma warning disable CA1416
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.UcobNative.GrandOctet;
using AnoMech.Scenarios.UwuNative.Annihilation;
using AnoMech.Windows;

namespace AnoMech.Tests;

public class RunEndingTests
{
    private const string SuccessMark = "9450";
    private static readonly Vector2 OutsideTheArena = new(40f, 0f);

    private static IEnumerable<TestCaseData> NativeScenarios()
        => from scenario in ScenarioCatalog.Create().Scenarios
           where scenario.GetType().Namespace!.Contains("Native") && scenario.AiStrats.Count > 0
           from spectator in new[] { false, true }
           select new TestCaseData(scenario.GetType(), spectator)
               .SetName($"Clear end {scenario.FullName()} {(spectator ? "watched" : "played")}");

    [TestCaseSource(nameof(NativeScenarios))]
    public void EveryNativeScenarioEndsWithTheSuccessMark(Type scenario, bool spectator)
    {
        var (run, timeline, status) = Run(scenario, new ScenarioRunOptions { Spectator = spectator });
        Assert.That(run.Passed, run.ToString);
        Assert.That(status, Is.EqualTo(SessionStatus.Succeeded));
        Assert.That(timeline.Rows.Count(r => r["kind"] == "ability" && r["id"] == SuccessMark), Is.EqualTo(1));
    }

    // A player who stands still from the start and is spared every hit leaves steps no clean run
    // takes; none of them may hold the timeline open.
    [TestCaseSource(nameof(PlayedNativeScenarios))]
    public void EveryNativeScenarioEndsForAnIdlePlayerInGodMode(Type scenario)
    {
        var (run, _, status) = Run(scenario, new ScenarioRunOptions
        {
            GodMode = true, Takeovers = [new Takeover(0.1f, null)], WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Failure, Is.Null.Or.EqualTo("mechanic mistake"), run.ToString);
        Assert.That(status, Is.GreaterThanOrEqualTo(SessionStatus.RunningWithMistake), run.ToString);
    }

    private static IEnumerable<TestCaseData> PlayedNativeScenarios()
        => from scenario in ScenarioCatalog.Create().Scenarios
           where scenario.GetType().Namespace!.Contains("Native") && scenario.AiStrats.Count > 0
           select new TestCaseData(scenario.GetType()).SetName($"Idle end {scenario.FullName()}");

    [Test]
    public void GodModeStopsSoonAfterTheWholePartyWouldBeDown()
    {
        var failed = 0;
        var wipedAt = 0f;
        var (run, _, status) = Run(typeof(UwuAnnihilationScenario), new ScenarioRunOptions
        {
            GodMode = true, WriteArtifactsOnFailure = false,
            BeforeStart = (g, _) => g.RunFailed += () => failed++,
            Probe = p =>
            {
                if (!p.Crossed(5f)) return;
                wipedAt = p.Time;
                KillAll(p);
            },
        });
        Assert.That(status, Is.EqualTo(SessionStatus.Frozen));
        Assert.That(run.Elapsed - wipedAt, Is.InRange(4.9f, 5.2f));
        Assert.That(run.Deaths, Is.Empty);
        Assert.That(failed, Is.EqualTo(1));
    }

    [Test]
    public void GodModePlaysOnWhenOneMemberWouldHaveLived()
    {
        var (_, _, status) = Run(typeof(UwuAnnihilationScenario), new ScenarioRunOptions
        {
            GodMode = true, StopAt = 20f,
            Probe = p =>
            {
                if (!p.Crossed(5f)) return;
                foreach (var member in p.World.Party.AllMembers().Skip(1).ToList()) member.Die(1);
            },
        });
        Assert.That(status, Is.EqualTo(SessionStatus.RunningWithMistake));
    }

    [Test]
    public void GodModeDoesNotAddUpDeathsFarApart()
    {
        var next = 0;
        var (_, _, status) = Run(typeof(UwuAnnihilationScenario), new ScenarioRunOptions
        {
            GodMode = true, StopAt = 40f,
            Probe = p =>
            {
                if (next >= 8 || p.Time < 2f + 4f * next) return;
                p.World.Party.AllMembers().ElementAt(next++).Die(1);
            },
        });
        Assert.That(next, Is.EqualTo(8));
        Assert.That(status, Is.EqualTo(SessionStatus.RunningWithMistake));
    }

    [Test]
    public void GodModeReportsEachStepOutsideTheArenaOnce()
    {
        var issues = 0;
        Run(typeof(UcobGrandOctetScenario), new ScenarioRunOptions
        {
            GodMode = true, StopAt = 9f, PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(1f, OutsideTheArena), new Takeover(4f, Vector2.Zero), new Takeover(6f, OutsideTheArena)],
            Probe = p => issues = p.Game.LastRun!.Issues.Count(i => i.Description.Contains("Walked out of arena")),
        });
        Assert.That(issues, Is.EqualTo(2));
    }

    [Test]
    public void AFinishedRunJudgesNobodyAnyMore()
    {
        var fake = FakeGame.Install();
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        using var game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        game.RunScenario(new LegacyRunScenarioParams(new ShortScenario(), PartyRole.MainTank, 0, 0, 0));
        for (var i = 0; i < 1200 && game.Status != SessionStatus.Succeeded; i++) fake.Frame(1f / 60f, game.Tick);
        Assert.That(game.Status, Is.EqualTo(SessionStatus.Succeeded));

        Assert.That(game.World.Party.Player!.Die(1), Is.False);
        game.World.Fail("late", freeze: true);
        for (var i = 0; i < 600; i++) fake.Frame(1f / 60f, game.Tick);

        Assert.That(game.Status, Is.EqualTo(SessionStatus.Succeeded));
        Assert.That(game.LastRun!.Issues, Is.Empty);
        AssertRow(game, stopEnabled: true, pause: false);

        game.Reset();
        fake.Frame(1f / 60f, game.Tick);
        Assert.That(game.Status, Is.EqualTo(SessionStatus.InZone));
        AssertRow(game, stopEnabled: false, pause: false);
    }

    [Test]
    public void ALiveRunOffersStopRestartLeaveAndPause()
    {
        var seen = false;
        Run(typeof(UwuAnnihilationScenario), new ScenarioRunOptions
        {
            StopAt = 3f,
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                seen = true;
                AssertRow(p.Game, stopEnabled: true, pause: true);
            },
        });
        Assert.That(seen, Is.True);
    }

    [TestCase(40f)] [TestCase(105f)]
    public void TheButtonsFitOneRow(float leaveLabel)
    {
        const float available = 350f, spacing = 8f;
        var (button, leave) = ScenarioRunControls.Widths(available, spacing, 140f, leaveLabel);
        Assert.That(button * 3 + leave + spacing * 3, Is.LessThanOrEqualTo(available));
        Assert.That(leave, Is.GreaterThanOrEqualTo(leaveLabel));
        Assert.That(ScenarioRunControls.Widths(2000f, spacing, 140f, leaveLabel), Is.EqualTo((140f, 140f)));
    }

    // Were Stop to vanish as a session's run ends, the second click of a double click on it would
    // land on Return to inn.
    [Test]
    public void ASessionKeepsStopInPlaceWhenItsRunEnds()
    {
        var seen = false;
        Run(typeof(UwuAnnihilationScenario), new ScenarioRunOptions
        {
            StopAt = 3f,
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                seen = true;
                var live = ScenarioRunControls.Evaluate(p.Game, inSession: true, sessionRunActive: true);
                var ended = ScenarioRunControls.Evaluate(p.Game, inSession: true, sessionRunActive: false);
                Assert.That((live.StartEnabled, live.Stop, live.StopEnabled, live.Leave), Is.EqualTo((false, true, true, true)));
                Assert.That((ended.StartEnabled, ended.Stop, ended.StopEnabled, ended.Leave), Is.EqualTo((true, true, false, true)));
            },
        });
        Assert.That(seen, Is.True);
    }

    [Test]
    public void ADoubleClickOnStartCountsOnce()
    {
        var clicks = new StartClickGuard();
        Assert.That(clicks.Accept(), Is.True);
        clicks.Tick(5f);
        Assert.That(clicks.Accept(), Is.False, "a stalled frame is not time to react in");
        for (var i = 0; i < 61; i++) clicks.Tick(1f / 60f);
        Assert.That(clicks.Accept(), Is.True);
    }

    private static void AssertRow(Game game, bool stopEnabled, bool pause)
        => Assert.That(ScenarioRunControls.Evaluate(game, inSession: false, sessionRunActive: false), Is.EqualTo(
            new ScenarioRunControls(StartEnabled: true, Stop: true, StopEnabled: stopEnabled, Leave: true, LeaveEnabled: true, Pause: pause)));

    private static void KillAll(ScenarioProbe p)
    {
        foreach (var member in p.World.Party.AllMembers().ToList()) member.Die(1);
    }

    private static (ScenarioRun Run, SimTimeline Timeline, SessionStatus Status) Run(Type scenario, ScenarioRunOptions options)
    {
        SimTimeline? timeline = null;
        var status = SessionStatus.Offline;
        var run = ScenarioRun.Execute(scenario, 0, 7391, options with
        {
            ConfigureNative = f => timeline = f.Timeline,
            Configure = c => c.EnableMechanicResultMarks = true,
            Probe = p =>
            {
                options.Probe?.Invoke(p);
                status = p.Game.Status;
            },
        });
        return (run, timeline!, status);
    }

    private sealed class ShortScenario : IScenario
    {
        public string Name => "Short";
        public IPhase Phase => AnoMech.Scenarios.FruNative.FruZone.P1;
        public IReadOnlyList<AnoMech.Core.Game.Ai.IScenarioAi> AiStrats => [];
        public bool SupportsSolo => true;
        public void Run(SimWorld world, int? selectedAi) => world.Events.Add(0.1f, () => { });
    }
}
