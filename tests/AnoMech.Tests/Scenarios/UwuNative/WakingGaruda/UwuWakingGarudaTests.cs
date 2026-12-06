using AnoMech.Scenarios.UwuNative.WakingGaruda;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

public class UwuWakingGarudaTests
{
    [Test]
    public void TheOffTanksMesohighWakesGaruda()
    {
        var woken = false;
        var run = ScenarioRun.Execute(typeof(UwuWakingGarudaScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(UwuWakingGarudaScenario.WickedWheelAt))
                    woken = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEnemy>().Any(e => e.HasStatus(StatusId.Woken));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(woken, Is.True);
    }

    [Test]
    public void AMainTankLeftInFrontOfGarudaDiesToSlipstream()
        => Negative<UwuWakingGarudaScenario>(MainTank)
            .TeleportAt(UwuWakingGarudaScenario.FirstSlipstreamAt, to: new(0f, -6f))
            .ShouldKill(ActionId.Slipstream, MainTank);

    [Test]
    public void AHealerOutsideWickedWheelDiesToTheWokenTornado()
        => Negative<UwuWakingGarudaScenario>(RegenHealer)
            .TeleportAt(UwuWakingGarudaScenario.WickedWheelHitAt + 0.2f, to: new(5f, 5f))
            .ShouldKill(ActionId.WickedTornado, RegenHealer);
}
