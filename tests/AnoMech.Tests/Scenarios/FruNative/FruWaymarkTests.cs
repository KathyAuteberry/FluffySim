using AnoMech.Core.Game;
using AnoMech.Scenarios;
using AnoMech.Scenarios.FruNative;

namespace AnoMech.Tests;

public class FruWaymarkTests
{
    [Test]
    public void EveryManaAndElementalStrategyBringsItsOwnWaymarks()
    {
        var presets = FruZone.Instance.WaymarkPresets.Select(p => p.Name).ToArray();
        var strats = ScenarioCatalog.Create().Scenarios
            .Where(s => s.Phase.Zone == FruZone.Instance)
            .SelectMany(s => s.AiStrats)
            .Where(ai => ai.Region == "JP" || ai.Group == "JP")
            .ToArray();
        Assert.That(strats, Is.Not.Empty);
        foreach (var strat in strats)
            Assert.That(strat.WaymarkPreset, Is.AnyOf("Mana", "Elemental").And.AnyOf(presets), strat.Name);
    }

    [Test]
    public void ElementalNumbersRunClockwiseFromNorthwest()
    {
        var elemental = FruZone.Instance.WaymarkPresets.Single(p => p.Name == "Elemental").Markers.ToDictionary(m => m.Slot, m => m.Offset);
        Assert.That(elemental[WaymarkSlot.One].X, Is.Negative);
        Assert.That(elemental[WaymarkSlot.One].Z, Is.Negative);
        Assert.That(elemental[WaymarkSlot.Two].X, Is.Positive);
        Assert.That(elemental[WaymarkSlot.Two].Z, Is.Negative);
        Assert.That(elemental[WaymarkSlot.Three].X, Is.Positive);
        Assert.That(elemental[WaymarkSlot.Three].Z, Is.Positive);
        Assert.That(elemental[WaymarkSlot.Four].X, Is.Negative);
        Assert.That(elemental[WaymarkSlot.Four].Z, Is.Positive);
    }
}
