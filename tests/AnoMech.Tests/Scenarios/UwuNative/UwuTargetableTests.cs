using System.Globalization;
using AnoMech.Scenarios.UwuNative.Annihilation;
using AnoMech.Scenarios.UwuNative.Friction;
using AnoMech.Scenarios.UwuNative.InfernalNails;
using AnoMech.Scenarios.UwuNative.Predation;
using AnoMech.Scenarios.UwuNative.PrimalRoulette;
using AnoMech.Scenarios.UwuNative.Suppression;
using AnoMech.Scenarios.UwuNative.Ultima;
using AnoMech.Scenarios.UwuNative.WakingTitan;
using AnoMech.Scenarios.UwuNative.WokenTitan;

namespace AnoMech.Tests;

public class UwuTargetableTests
{
    private const string Targetable = "0x36";

    [TestCase(typeof(UwuPredationScenario))]
    [TestCase(typeof(UwuAnnihilationScenario))]
    [TestCase(typeof(UwuSuppressionScenario))]
    [TestCase(typeof(UwuPrimalRouletteScenario))]
    [TestCase(typeof(UwuUltimaScenario))]
    public void ThePrimalsCannotBeTargetedDuringUltima(Type scenario)
    {
        foreach (var primal in new[] { "Garuda", "Ifrit", "Titan" })
            Assert.That(Changes(scenario, primal).Where(c => c.On), Is.Empty, primal);
    }

    [TestCase(typeof(UwuAnnihilationScenario), "the Ultima Weapon", 9.98f, 14.22f, 46.84f, 51.08f)]
    [TestCase(typeof(UwuFrictionScenario), "Garuda", 33.74f, 38.02f, 68.64f, 72.93f)]
    [TestCase(typeof(UwuInfernalNailsScenario), "Ifrit", 61.63f, 65.87f, 109.76f, 125.49f)]
    [TestCase(typeof(UwuWakingTitanScenario), "Titan", 14.36f, 21.96f)]
    [TestCase(typeof(UwuWokenTitanScenario), "Titan", 19.44f, 27.04f)]
    public void ABossCannotBeTargetedWhileItJumps(Type scenario, string boss, params float[] leavesAndReturns)
    {
        var changes = Changes(scenario, boss).ToArray();
        var first = Array.FindIndex(changes, c => !c.On);
        Assert.That(first, Is.GreaterThan(0), "targetable before the first jump");
        Assert.That(changes[first..].Select(c => c.At), Is.EqualTo(leavesAndReturns).Within(0.1f));
        Assert.That(changes[first..].Select(c => c.On), Is.EqualTo(leavesAndReturns.Select((_, i) => i % 2 == 1)));
    }

    private static IEnumerable<(float At, bool On)> Changes(Type scenario, string boss)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { ConfigureNative = f => native = f });
        return native!.Timeline.Rows
            .Where(r => r["kind"] == "ac" && r["id"] == Targetable && r["actor_name"].Equals(boss, StringComparison.OrdinalIgnoreCase))
            .Select(r => (float.Parse(r["t"], CultureInfo.InvariantCulture), r["p"] == "0x1"));
    }
}
