using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.Apocalypse;

namespace AnoMech.Tests;

// A slow frame fires Darkest Dance late, and the Oracle lands that much later: the tank who takes the
// knockback must still aim from where she lands.
public class FruApocalypseFrameRateTests
{
    [Test]
    public void EveryoneLivesAtLowFrameRates([Values(15f, 20f, 30f)] float fps, [Values(0, 1)] int strategy, [Values(8, 9, 13)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strategy, seed,
            new ScenarioRunOptions { FrameSeconds = 1 / fps, PlayerRole = PartyRole.CasterDps, WriteArtifactsOnFailure = false });
        Assert.That(run.Deaths.Select(d => $"{d.Role} {d.Time:F2} {d.Cause}"), Is.Empty);
        Assert.That(run.Passed, run.Failure);
    }
}
