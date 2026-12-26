using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class NativeBotDifficultyTests
{
    // Duties whose bots react; the others still move the same on both difficulties.
    private static readonly string[] Duties = ["Aloalo", "Dsr", "Fru", "Top", "Dmu", "Tea", "Uwu", "Ucob"];

    // Scenarios where both difficulties move alike, and why.
    private static readonly Dictionary<string, string> Alike = new()
    {
        ["FruFallOfFaithScenario"] = "Mana moves at once on both difficulties",
    };

    private static IEnumerable<TestCaseData> Strats() =>
        from scenario in ScenarioCatalog.Create().Scenarios
        where Duties.Any(d => scenario.GetType().Namespace!.StartsWith($"AnoMech.Scenarios.{d}Native.")) && !Alike.ContainsKey(scenario.GetType().Name)
        from strat in scenario.AiStrats.Select((ai, index) => (ai, index))
        select new TestCaseData(scenario.GetType(), strat.index).SetName($"{scenario.FullName()} [{strat.ai.Name}] bots react");

    [TestCaseSource(nameof(Strats))]
    public void BotsReactLaterOnHardAndClearEitherWay(Type scenario, int strat)
    {
        var easy = Reactions(scenario, strat, BotDifficulty.Easy);
        var hard = Reactions(scenario, strat, BotDifficulty.Hard);
        TestContext.Out.WriteLine($"easy {easy.Average():F2}s over {easy.Count} moves, hard {hard.Average():F2}s over {hard.Count}");
        Assert.That(hard.Average() - easy.Average(), Is.GreaterThan(.05f));
    }

    private static List<float> Reactions(Type scenario, int strat, BotDifficulty difficulty)
    {
        var waits = new List<float>();
        foreach (var seed in new[] { 11, 12 })
        {
            var run = ScenarioRun.Execute(scenario, strat, seed, new()
            {
                BotDifficulty = difficulty,
                Probe = p =>
                {
                    if (p.World.Events.IsEmpty || p.World.BotMovement.Departures.Count <= seen) return;
                    foreach (var d in p.World.BotMovement.Departures.Skip(seen))
                        if (d.WasStanding && d.Distance is 0f or > 1f) waits.Add(d.DepartAt - d.RequestedAt);
                    seen = p.World.BotMovement.Departures.Count;
                },
            });
            seen = 0;
            Assert.That(run.Passed, run.ToString);
        }
        return waits;
    }

    private static int seen;
}
