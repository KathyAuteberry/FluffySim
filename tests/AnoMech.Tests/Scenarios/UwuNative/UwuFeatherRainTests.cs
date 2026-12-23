using System.Globalization;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.Annihilation;
using AnoMech.Scenarios.UwuNative.Friction;
using AnoMech.Scenarios.UwuNative.Midruda;
using AnoMech.Scenarios.UwuNative.Predation;
using AnoMech.Scenarios.UwuNative.PrimalRoulette;
using AnoMech.Scenarios.UwuNative.Suppression;
using AnoMech.Scenarios.UwuNative.WakingGaruda;

namespace AnoMech.Tests;

public class UwuFeatherRainTests
{
    // Players are marked at the shriek, and the feathers start to fall this long after it.
    private const float ShriekToFeathers = 1.5f;

    [TestCase(typeof(UwuFrictionScenario))]
    [TestCase(typeof(UwuWakingGarudaScenario))]
    [TestCase(typeof(UwuMidrudaScenario))]
    [TestCase(typeof(UwuPredationScenario))]
    [TestCase(typeof(UwuAnnihilationScenario))]
    [TestCase(typeof(UwuSuppressionScenario))]
    [TestCase(typeof(UwuPrimalRouletteScenario))]
    public void EveryFeatherRainFollowsAShriek(Type scenario)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { ConfigureNative = f => native = f });
        var rows = native!.Timeline.Rows;
        var shriek = SimTimeline.Params(UwuConstants.TimelineId.WarpStart2);
        var shrieks = rows.Where(r => r["kind"] == "ac" && r["id"] == "0x197" && r["p"] == shriek).Select(Time).ToArray();
        var feathers = rows.Where(r => r["kind"] == "cast" && r["id"] == UwuConstants.ActionId.FeatherRain.ToString()).Select(Time).Distinct().ToArray();
        Assert.That(feathers, Is.Not.Empty);
        foreach (var at in feathers)
            Assert.That(shrieks.Select(s => MathF.Abs(at - s - ShriekToFeathers)).Min(), Is.LessThan(0.2f), $"feathers at {at}, shrieks at {string.Join(", ", shrieks)}");
    }

    private static float Time(IReadOnlyDictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);
}
