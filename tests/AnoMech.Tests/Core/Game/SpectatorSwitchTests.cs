using AnoMech.Scenarios.DsrNative.Nidhogg;

namespace AnoMech.Tests;

public class SpectatorSwitchTests
{
    [TestCase(false)] [TestCase(true)]
    public void AStayKeepsTheModeItBeganWithUntilItIsLeft(bool spectating)
    {
        FakeGame? native = null;
        var probed = false;
        ScenarioRun.Execute(typeof(DsrNidhoggScenario), 0, 7391, new()
        {
            Spectator = spectating, StopWhen = _ => probed, WriteArtifactsOnFailure = false,
            ConfigureNative = f => native = f,
            Probe = p =>
            {
                if (probed || !p.Crossed(2)) return;
                probed = true;
                Assert.That(p.Game.SpectatorSwitchRefusal(spectating), Is.Null);
                Assert.That(p.Game.SpectatorSwitchRefusal(!spectating), Is.Not.Null);

                p.Game.Reset();
                native!.Frame(0, p.Game.Tick);
                Assert.That(p.Game.IsScenarioActive, Is.False);
                Assert.That(p.Game.SpectatorSwitchRefusal(spectating), Is.Null);
                Assert.That(p.Game.SpectatorSwitchRefusal(!spectating), Is.Not.Null);

                p.Game.LeaveNow();
                Assert.That(p.Game.SpectatorSwitchRefusal(!spectating), Is.Null);
            },
        });
        Assert.That(probed, Is.True);
    }
}
