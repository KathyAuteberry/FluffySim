using AnoMech.Postmortem.Live;
using AnoMech.Scenarios;

namespace AnoMech.Tests.Postmortem.Live;

public class SelectedStrategiesTests
{
    [Test]
    public void AnswersWithTheSavedStrategysName()
    {
        var scenarios = ScenarioCatalog.Create().Scenarios;
        var scenario = scenarios.First(s => s.AiStrats.Count > 1);
        var other = scenarios.First(s => s != scenario && s.AiStrats.Count > 0);
        var saved = new Dictionary<string, string>
        {
            [scenario.FullName()] = SelectedStrategies.Key(scenario.AiStrats[1]),
            [other.FullName()] = "JP\nRemoved long ago",
        };
        var result = SelectedStrategies.Of(scenarios, saved);
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[scenario.GetType()], Is.EqualTo(scenario.AiStrats[1].Name));
    }
}
