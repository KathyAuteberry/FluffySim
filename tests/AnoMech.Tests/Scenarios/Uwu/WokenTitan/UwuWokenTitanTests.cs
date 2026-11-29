using AnoMech.Scenarios.Uwu.WokenTitan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuWokenTitanTests
{
    [TestCase(0)]
    [TestCase(90)]
    [TestCase(180)]
    [TestCase(270)]
    public void BotsDodgeBothLandslideSets(int landing)
    {
        var run = ScenarioRun.Execute(typeof(UwuWokenTitanScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((UwuWokenTitanStateOverrides)o).Landing = landing,
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Titan north at (0,-14) aims at the off tank in front of him; (3.75,-4.7) lies 22° off his line
    // to the centre, between the first lines and on one of the bisecting second set.
    [Test]
    public void APlayerWhoDoesNotStepIntoTheFirstLinesDiesToTheSecond()
        => Negative<UwuWokenTitanScenario>(MeleeDpsA)
            .Overrides<UwuWokenTitanStateOverrides>(o => o.Landing = 0)
            .TeleportAt(UwuWokenTitanScenario.LandslideAt + 2.4f, to: new(3.75f, -4.7f))
            .ShouldKill(ActionId.LandslideAwaken, MeleeDpsA);
}
