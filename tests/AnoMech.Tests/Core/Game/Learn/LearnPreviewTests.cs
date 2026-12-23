using System.Numerics;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class LearnPreviewTests
{
    // Bots' standing jitter also moves the spot the player is given.
    private const float SameSpot = 1f;

    private static IEnumerable<TestCaseData> Strats()
        => from entry in LearnCircles.Scenarios().Select((scenario, index) => (scenario, index))
           from strat in Enumerable.Range(0, entry.scenario.AiStrats.Count)
           select new TestCaseData(entry.index, strat).SetName($"{{m}}({entry.scenario.GetType().Name},{strat})");

    [TestCaseSource(nameof(Strats))]
    public void EveryStepShownAheadIsTheOneTheStratThenOrders(int scenario, int strat)
    {
        var wrong = new List<string>();
        foreach (var seat in PerRole.All)
        {
            var shown = new Dictionary<GuidanceStep, Vector3>();
            ScenarioRun.Execute(LearnCircles.Scenarios().ElementAt(scenario).GetType(), strat, 1 + (int)seat, new()
            {
                ScenarioFactory = () => LearnCircles.Scenarios().ElementAt(scenario),
                Learn = true,
                PlayerRole = seat,
                WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    if (p.World.Guidance is not { } guidance) return;
                    foreach (var (step, spot) in shown.Where(s => !s.Key.Planned).ToList())
                    {
                        shown.Remove(step);
                        if (Vector3.Distance(spot, step.Spot) > SameSpot)
                            wrong.Add($"{seat} {step.Label} at {p.Time:F1}: showed {spot}, then ordered {step.Spot}");
                    }
                    foreach (var step in guidance.Upcoming)
                    {
                        shown[step] = step.Spot;
                        if (step.Deadline < p.Time && wrong.All(w => !w.StartsWith($"{seat} {step.Label} still")))
                            wrong.Add($"{seat} {step.Label} still shown ahead at {p.Time:F1}, after its deadline");
                    }
                },
            });
        }
        Assert.That(wrong, Is.Empty);
    }
}
