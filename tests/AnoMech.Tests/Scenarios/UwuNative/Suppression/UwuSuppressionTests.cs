using AnoMech.Scenarios;
using AnoMech.Scenarios.UwuNative.Suppression;

namespace AnoMech.Tests;

public class UwuSuppressionTests
{
    [Test]
    public void TheBotsClearEveryRoll([Range(1, 24)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(UwuSuppressionScenario), 0, seed);
        Assert.That(run.Passed, run.ToString);
    }
}
