using AnoMech.Postmortem.Live;
using AnoMech.Scenarios;

namespace AnoMech.Tests.Postmortem.Live;

public class SelectedStrategiesTests
{
    [Test]
    public void TheDutysGroupIsTheLastScenariosOrTheOneAllAgreeOn()
    {
        var scenarios = ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone.TerritoryId == ReviewDuties.FuturesRewritten
            && s.AiStrats.Any(a => a.Group == "Mana") && s.AiStrats.Any(a => a.Group == "Elemental")).Take(2).ToList();
        Assert.That(scenarios, Has.Count.EqualTo(2));
        string Key(int i, string group) => SelectedStrategies.Key(scenarios[i].AiStrats.First(a => a.Group == group));
        var saved = new Dictionary<string, string> { [scenarios[0].FullName()] = Key(0, "Mana"), [scenarios[1].FullName()] = "JP\nRemoved long ago" };
        string? Group(string last) => SelectedStrategies.Group(scenarios, saved, last, ReviewDuties.FuturesRewritten);
        Assert.That(Group(""), Is.EqualTo("Mana"));
        saved[scenarios[1].FullName()] = Key(1, "Elemental");
        Assert.That(Group(""), Is.Null);
        Assert.That(Group(scenarios[1].FullName()), Is.EqualTo("Elemental"));
        Assert.That(SelectedStrategies.Group(scenarios, saved, "", ReviewDuties.DancingMad), Is.Null);
    }
}
