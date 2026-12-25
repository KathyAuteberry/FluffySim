using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class LearnTextTests
{
    private const int Seeds = 2;

    private static IEnumerable<TestCaseData> Strats()
        => from entry in LearnCircles.Scenarios().Select((scenario, index) => (scenario, index))
           from strat in Enumerable.Range(0, entry.scenario.AiStrats.Count)
           select new TestCaseData(entry.index, strat).SetName($"{{m}}({entry.scenario.GetType().Name},{strat})");

    [TestCaseSource(nameof(Strats))]
    public void EveryPlaceToStandHasItsOwnText(int scenario, int strat)
    {
        var untitled = new SortedSet<string>();
        foreach (var seat in PerRole.All)
            for (var seed = 1; seed <= Seeds; seed++)
            {
                PlayerGuidance? guidance = null;
                ScenarioRun.Execute(LearnCircles.Scenarios().ElementAt(scenario).GetType(), strat, seed * 10 + (int)seat, new()
                {
                    ScenarioFactory = () => LearnCircles.Scenarios().ElementAt(scenario),
                    Learn = true,
                    PlayerRole = seat,
                    WriteArtifactsOnFailure = false,
                    Probe = p => guidance ??= p.World.Guidance,
                });
                foreach (var step in guidance!.Steps.Where(s => s.IsMove && guidance.Texts?.LearnTexts.ContainsKey(s.Label) != true))
                    untitled.Add(step.Label);
            }
        Assert.That(untitled, Is.Empty);
    }
}
