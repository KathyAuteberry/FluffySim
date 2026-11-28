#pragma warning disable CA1416
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aloalo;

namespace AnoMech.Tests;

// JESUS TAKE THE WHEEL: four bots, the camera on one seat.
public class AloaloSpectatorTests
{
    private static IEnumerable<IScenario> Scenarios() => ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone is AloaloZone);

    private static IEnumerable<TestCaseData> Runs() =>
        from scenario in Scenarios()
        from strat in Enumerable.Range(0, scenario.AiStrats.Count)
        from role in PartyLayout.LightParty.Seats
        from difficulty in new[] { BotDifficulty.Easy, BotDifficulty.Hard }
        select new TestCaseData(scenario.GetType(), strat, role, difficulty)
            .SetName($"Spectator {scenario.FullName()} [{scenario.AiStrats[strat].Name}] {role} {difficulty}");

    [Test]
    public void EveryAloaloEntryAcceptsSpectatorMode()
    {
        Assert.That(Scenarios(), Is.Not.Empty);
        foreach (var scenario in Scenarios()) Assert.That(scenario.SupportsSpectator, Is.True, scenario.FullName());
    }

    [TestCaseSource(nameof(Runs))]
    public void EverySeatCompletesWithFourBots(Type scenario, int strat, PartyRole role, BotDifficulty difficulty)
    {
        var checkedParty = false;
        var run = ScenarioRun.Execute(scenario, strat, 7391, new()
        {
            Spectator = true, PlayerRole = role, UserActionsEnabled = true, BotDifficulty = difficulty,
            Probe = p =>
            {
                if (checkedParty) return;
                checkedParty = true;
                Assert.That(p.World.Party.AllMembers().Count(), Is.EqualTo(4));
                Assert.That(p.World.Party.AllMembers(), Has.All.TypeOf<SimPartyNpc>());
                Assert.That(p.World.Party.Player, Is.Null);
                Assert.That(p.Game.WatchedRole, Is.EqualTo(role));
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
