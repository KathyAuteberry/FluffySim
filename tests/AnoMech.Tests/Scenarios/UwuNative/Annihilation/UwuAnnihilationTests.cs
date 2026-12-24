using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.Annihilation;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuAnnihilationTests
{
    [Test]
    public void StandingWithTheMesohighHolderKills()
        => Negative<UwuAnnihilationScenario>(MainTank)
            .TeleportAt(UwuAnnihilationScenario.MesohighAt[0] - 0.3f, new Vector2(-3f, 6f))
            .FreezeAt(UwuAnnihilationScenario.MesohighAt[0] - 0.2f)
            .ShouldKill(UwuConstants.ActionId.Mesohigh, MainTank);

    [Test]
    public void TheCrossAfterCrimsonCycloneKillsInFrontOfUltima()
        => Negative<UwuAnnihilationScenario>(MainTank)
            .TeleportAt(UwuAnnihilationScenario.CrimsonCycloneCrossAt - 0.3f, new Vector2(0f, -14f))
            .FreezeAt(UwuAnnihilationScenario.CrimsonCycloneCrossAt - 0.2f)
            .ShouldKill(UwuConstants.ActionId.CrimsonCycloneAwaken, MainTank);

    // The main tank's third orb, taken a second too early.
    [Test]
    public void WaitingOnTheThirdOrbKillsWithTheCross()
        => Negative<UwuAnnihilationScenario>(MainTank)
            .TeleportAt(UwuAnnihilationScenario.OrbsAt[2], new Vector2(2.5f, -4.6f))
            .FreezeAt(UwuAnnihilationScenario.OrbsAt[2] + 0.1f)
            .ShouldKill(UwuConstants.ActionId.CrimsonCycloneAwaken, MainTank);

    [Test]
    public void SearingWindStaysOutOfReachOfTheTankOnTheOrbs([Values(RegenHealer, ShieldHealer)] PartyRole healer)
    {
        var closest = float.MaxValue;
        ScenarioRun.Execute(typeof(UwuAnnihilationScenario), 0, 7391, new ScenarioRunOptions
        {
            Overrides = o => ((UwuAnnihilationStateOverrides)o).SearingWindHealer = healer,
            Probe = probe =>
            {
                foreach (var pulse in new[] { 38.9f, 44.9f })
                    if (probe.Crossed(UwuAnnihilationScenario.AnnihilationAt + pulse))
                        closest = MathF.Min(closest, Vector3.Distance(probe.World.Party.Get(healer)!.Position, new Vector3(2.5f, 0f, -4.6f)));
            },
        });
        Assert.That(closest, Is.InRange(15.4f, 40f));
    }
}
