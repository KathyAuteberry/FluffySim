using AnoMech.Scenarios.TopNative.LimitlessSynergy;
using S = AnoMech.Scenarios.TopNative.LimitlessSynergy.TopLimitlessSynergyScenario;

namespace AnoMech.Tests;

public class TopLimitlessSynergyTests
{
    [Test]
    public void TheRestOfTheLaserShowerBarIsFastForwarded()
    {
        var framesAfterCosmoMemory = 0;
        var run = ScenarioRun.Execute(typeof(TopLimitlessSynergyScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p => { if (p.Time > S.FastForwardFrom) framesAfterCosmoMemory++; },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThanOrEqualTo(S.LaserShowerEnd).And.LessThan(S.LaserShowerEnd + 2f), run.ToString);
        var realSeconds = framesAfterCosmoMemory * ScenarioRun.FrameSeconds;
        Assert.That(realSeconds, Is.LessThan((S.LaserShowerEnd - S.FastForwardFrom) / S.FastForwardSpeed + 2f));
    }
}
