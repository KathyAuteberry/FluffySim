using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.DmuNative.Celestriad;

namespace AnoMech.Tests;

public class DmuCelestriadTowerRollTests
{
    [Test]
    public void NoTowerLightsInTwoSetsInARow()
    {
        var firstSets = new HashSet<string>();
        for (var seed = 1; seed <= 40; seed++)
        {
            IReadOnlyList<IReadOnlyList<int>>? sets = null;
            ScenarioRun.Execute(typeof(DmuCelestriadScenario), 0, seed, new()
            {
                StopAt = 0.5f, WriteArtifactsOnFailure = false,
                Probe = p => sets ??= ((DmuCelestriadScenario)p.Game.ActiveScenario!).LastState!.SetActiveTowers,
            });
            Assert.That(sets!.Select(s => s.Distinct().Count()), Is.All.EqualTo(4), $"seed {seed}");
            Assert.That(sets![0].Intersect(sets[1]), Is.Empty, $"seed {seed}");
            Assert.That(sets[1].Intersect(sets[2]), Is.Empty, $"seed {seed}");
            firstSets.Add(string.Join(",", sets[0]));
        }
        Assert.That(firstSets, Has.Count.GreaterThan(10));
    }
}
