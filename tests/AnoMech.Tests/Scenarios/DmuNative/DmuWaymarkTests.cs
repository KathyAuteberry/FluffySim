using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative;

namespace AnoMech.Tests;

public class DmuWaymarkTests
{
    [Test]
    public void EveryStrategyBringsItsOwnWaymarks()
    {
        var presets = DmuZone.Instance.WaymarkPresets.Select(p => p.Name).ToArray();
        var strats = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone == DmuZone.Instance).SelectMany(s => s.AiStrats).ToArray();
        Assert.That(strats.Select(ai => ai.Group), Does.Contain("Mana").And.Contain("Elemental"));
        foreach (var strat in strats) Assert.That(strat.WaymarkPreset, Is.AnyOf(presets), strat.Name);
    }
}
