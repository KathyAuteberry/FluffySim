using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class LearnCircleTests
{
    private const int Bearings = 8;

    // Their circles are not sized yet.
    private static readonly string[] Unsized = ["TopOversampledWaveCannon", "Tea", "Dmu", "FruApocalypse", "FruCrystallizeTime", "FruFulgentBlade", "Dsr", "Ucob"];

    private static bool IsSized(IScenario scenario) => !Unsized.Any(scenario.GetType().Name.StartsWith);

    private static IEnumerable<TestCaseData> Seats()
        => from entry in LearnCircles.Scenarios().Select((scenario, index) => (scenario, index))
           where IsSized(entry.scenario)
           from strat in Enumerable.Range(0, entry.scenario.AiStrats.Count)
           from seat in PerRole.All
           select new TestCaseData(entry.index, strat, seat).SetName($"{{m}}({entry.scenario.GetType().Name},{strat},{seat})");

    [TestCaseSource(nameof(Seats))]
    public void NobodyDiesWhenTheStudentStandsOnTheEdgeOfEveryGreenCircle(int scenario, int strat, PartyRole seat)
    {
        for (var i = 0; i < Bearings; i++)
        {
            var bearing = (i + (int)seat % 2 * 0.5f) * 360f / Bearings;
            var difficulty = (i / 2 + (int)seat) % 2 == 0 ? BotDifficulty.Easy : BotDifficulty.Hard;
            var stood = new List<string>();
            var run = LearnCircles.StandAtTheEdge(scenario, strat, seat, 1 + (int)seat * Bearings + i, bearing, stood: (step, at) => stood.Add($"{step.Label} from {at:F1}"), difficulty: difficulty);
            Assert.That(run.Passed, () => $"bearing {bearing}, {difficulty}, circles stood in: {string.Join(", ", stood)}\n{run}");
        }
    }
}
