using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative.BlackHole;
using AnoMech.Scenarios.DmuNative.KefkaSays;

namespace AnoMech.Tests;

public class LearnPacingTests
{
    private sealed record Sample(float Time, float Speed, bool AutoPaused);

    private static (ScenarioRun Run, List<Sample> Samples, IScenario Scenario) Learn(Type type, PartyRole seat, int seed)
    {
        var samples = new List<Sample>();
        IScenario? scenario = null;
        var run = ScenarioRun.Execute(type, 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Configure = c => c.LearnSlowMotion = true,
            Probe = p =>
            {
                scenario ??= p.Game.ActiveScenario;
                if (p.World.Guidance is { } guidance)
                    foreach (var action in guidance.OpenActions.ToList()) guidance.ActionUsed(action.ActionId);
                samples.Add(new(p.Time, Natives.ClientClock.Speed, p.Game.LearnAssist?.AutoPaused == true));
            },
        });
        return (run, samples, scenario!);
    }

    private static IEnumerable<TestCaseData> Cases()
    {
        yield return new TestCaseData(typeof(DmuKefkaSaysScenario), PartyRole.RegenHealer, 5);
        yield return new TestCaseData(typeof(DmuKefkaSaysScenario), PartyRole.MeleeDpsA, 6);
        yield return new TestCaseData(typeof(DmuBlackHoleScenario), PartyRole.MainTank, 5);
        yield return new TestCaseData(typeof(DmuBlackHoleScenario), PartyRole.CasterDps, 6);
    }

    [TestCaseSource(nameof(Cases))]
    public void SlowMotionStaysInsideTheScenariosWindowsAndReachesHalfSpeedInEach(Type type, PartyRole seat, int seed)
    {
        var (run, samples, scenario) = Learn(type, seat, seed);
        Assert.That(run.Passed, run.ToString);
        var windows = scenario.LearnPacing!.SlowWindows!;
        var tail = LearnAssist.SpeedingUpSeconds;
        Assert.That(samples.Where(s => s.Speed < 0.999f && !windows.Any(w => s.Time >= w.From && s.Time <= w.To + tail)).Select(s => s.Time), Is.Empty);
        foreach (var window in windows)
            Assert.That(samples.Where(s => s.Time >= window.From && s.Time <= window.To).Min(s => s.Speed), Is.EqualTo(LearnAssist.SlowSpeed).Within(0.02f), $"{window}");
    }

    [TestCaseSource(nameof(Cases))]
    public void SpeedChangesEaseOutWithoutJumps(Type type, PartyRole seat, int seed)
    {
        var (_, samples, _) = Learn(type, seat, seed);
        var steps = samples.Zip(samples.Skip(1), (a, b) => MathF.Abs(b.Speed - a.Speed)).ToArray();
        Assert.That(steps.Max(), Is.LessThan(0.08f));
    }

    [Test]
    public void BlackHolePausesOnceWhenTheDebuffsAreHandedOut()
    {
        var (run, samples, _) = Learn(typeof(DmuBlackHoleScenario), PartyRole.RegenHealer, 3);
        Assert.That(run.Passed, run.ToString);
        var pauses = samples.Where(s => s.AutoPaused).Select(s => s.Time).Distinct().ToArray();
        Assert.That(pauses, Has.Length.EqualTo(1));
        Assert.That(pauses[0], Is.EqualTo(8.37f + LearnAssist.PauseDelay).Within(0.05f));
    }
}
