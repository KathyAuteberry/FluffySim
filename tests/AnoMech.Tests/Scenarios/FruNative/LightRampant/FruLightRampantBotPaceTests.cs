using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.LightRampant;

namespace AnoMech.Tests;

public class FruLightRampantBotPaceTests
{
    private const float Assigned = 9.1f;
    private const float TowersResolved = 19.16f;

    [Test]
    public void EveryPuddlePairClears([Values(0, 1)] int strat, [Values] BotDifficulty difficulty, [Values] bool northFirst, [Range(0, 27)] int pair)
    {
        foreach (var spread in new[] { false, true })
        {
            var run = ScenarioRun.Execute(typeof(FruLightRampantScenario), strat, pair + (spread ? 100 : 0), new()
            {
                BotDifficulty = difficulty,
                Overrides = o =>
                {
                    var settings = (FruLightRampantStateOverrides)o;
                    settings.PuddlePair = pair; settings.Spread = spread; settings.NorthOrbFirst = northFirst; settings.WeightEdge = pair % 6;
                },
            });
            Assert.That(run.Passed, run.ToString);
        }
    }

    [Test]
    public void BotsReactBeforeRunningOut([Values(0, 1)] int strat, [Values] BotDifficulty difficulty, [Range(0, 3)] int seed)
    {
        var towers = new List<float>();
        var stacks = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruLightRampantScenario), strat, seed, new()
        {
            BotDifficulty = difficulty,
            Probe = p =>
            {
                Track(p, Assigned, 15f, towers);
                Track(p, TowersResolved + .02f, 24.8f, stacks);
            },
        });
        Assert.That(run.Passed, run.ToString);
        TestContext.Out.WriteLine($"towers: {Show(towers, Assigned)}; stacks: {Show(stacks, TowersResolved)}");
        Assert.Multiple(() =>
        {
            Assert.That(towers.Min() - Assigned, Is.GreaterThan(.6f));
            Assert.That(stacks.Order().ElementAt(stacks.Count / 2) - TowersResolved, Is.GreaterThan(.5f));
            Assert.That(stacks.Distinct().Count(), Is.GreaterThan(1));
        });
    }

    private readonly Dictionary<(float From, PartyRole Role), Vector3> origins = [];

    [SetUp]
    public void ForgetOrigins() => origins.Clear();

    private void Track(ScenarioProbe p, float from, float until, List<float> departures)
    {
        var state = ((FruLightRampantScenario)p.Game.ActiveScenario!).LastState!;
        foreach (var role in Enum.GetValues<PartyRole>().Where(r => (int)r < 8 && !state.PuddleTargets.Contains(r)))
        {
            if (p.Member(role) is not SimPartyNpc bot) continue;
            if (p.Crossed(from)) origins[(from, role)] = bot.Position;
            if (p.Time > from && p.Time < until && origins.TryGetValue((from, role), out var origin) && Vector3.Distance(bot.Position, origin) > .05f)
            {
                departures.Add(p.Time);
                origins.Remove((from, role));
            }
        }
    }

    private static string Show(List<float> times, float from) => string.Join(" ", times.Order().Select(t => $"+{t - from:F2}"));
}
