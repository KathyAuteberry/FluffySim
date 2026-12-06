#pragma warning disable CA1416
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.FruNative;
using AnoMech.Scenarios.DsrNative;

namespace AnoMech.Tests;

public class SpectatorCatalogTests
{
    // A scenario without a strat has nothing for the bots to play; JESUS TAKE THE WHEEL refuses it.
    internal static IEnumerable<IScenario> Scenarios() => ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Count > 0);

    private static IEnumerable<TestCaseData> Runs() =>
        from scenario in Scenarios()
        from strat in Enumerable.Range(0, scenario.AiStrats.Count)
        from role in scenario.Party.Seats
        from difficulty in new[] { BotDifficulty.Easy, BotDifficulty.Hard }
        select new TestCaseData(scenario.GetType(), strat, role, difficulty)
            .SetName($"Spectator {scenario.FullName()} [{scenario.AiStrats[strat].Name}] {role} {difficulty}");

    [TestCaseSource(nameof(Lifecycles))]
    public void EveryEntryCanRestartThenLeave(Type scenario, int strat, bool fail)
    {
        var watched = ((IScenario)Activator.CreateInstance(scenario)!).Party.Seats[^1];
        FakeGame? native = null;
        var restarted = false;
        var left = false;
        var starts = 0;
        var killed = false;
        var run = ScenarioRun.Execute(scenario, strat, 7391, new()
        {
            Spectator = true, PlayerRole = watched, StopAt = 5,
            ConfigureNative = f => native = f,
            BeforeStart = (g, _) => g.RunStarted += (_, _) => starts++,
            StopWhen = _ => left,
            Probe = p =>
            {
                if (fail && !killed && p.Time > 1)
                {
                    killed = true;
                    p.Member(watched)!.Die(123, "intentional spectator lifecycle failure");
                }
                if (!restarted && p.Time > 2)
                {
                    restarted = true;
                    p.Game.Paused = true;
                    p.Game.Restart();
                }
                if (starts != 2 || left || p.Time < 3) return;
                left = true;
                p.Game.Leave();
                native!.Frame(0, p.Game.Tick);
                Assert.That(native.SpectatorCamera.Target, Is.Null);
                Assert.That(native.PlayerInput.SpectatorInput, Is.False);
                Assert.That(native.BattleCharas.OccupiedSlots, Is.Zero);
                Assert.That(p.World.Party.AllMembers(), Is.Empty);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(restarted && left, Is.True);
        Assert.That(starts, Is.EqualTo(2));
        Assert.That(run.Deaths.Count, Is.EqualTo(fail ? 1 : 0));
    }

    private static IEnumerable<TestCaseData> Lifecycles() =>
        from scenario in Scenarios()
        from strat in Enumerable.Range(0, scenario.AiStrats.Count)
        from fail in new[] { false, true }
        select new TestCaseData(scenario.GetType(), strat, fail)
            .SetName($"Spectator lifecycle {scenario.FullName()} [{scenario.AiStrats[strat].Name}] failed={fail}");

    [TestCaseSource(nameof(Runs))]
    public void EverySeatCompletesWithOrdinaryBots(Type scenario, int strat, PartyRole role, BotDifficulty difficulty)
    {
        var seats = ((IScenario)Activator.CreateInstance(scenario)!).Party.Seats;
        FakeGame? native = null;
        var initialized = false;
        var run = ScenarioRun.Execute(scenario, strat, 7391, new()
        {
            Spectator = true, PlayerRole = role, UserActionsEnabled = true, BotDifficulty = difficulty,
            ConfigureNative = f => native = f,
            Probe = p =>
            {
                if (initialized) return;
                initialized = true;
                Assert.That(p.World.Party.AllMembers().Count(), Is.EqualTo(seats.Count));
                Assert.That(p.World.Party.AllMembers(), Has.All.TypeOf<SimPartyNpc>());
                Assert.That(p.World.Party.Player, Is.Null);
                Assert.That(p.Game.WatchedRole, Is.EqualTo(role));
                Assert.That(native!.SpectatorCamera.Target, Is.SameAs(p.Member(role)!.Proxy));
                var rows = native.PartyHud.Members;
                Assert.That(rows, Has.Count.EqualTo(seats.Count));
                Assert.That(rows[0].Role, Is.EqualTo(role));
                Assert.That(rows.Select(r => r.Role), Is.EquivalentTo(seats));
                Assert.That(rows.Select(r => r.Actor), Is.Unique);
                Assert.That(rows.Select(r => r.Actor), Does.Not.Contain(native.BattleCharas.Player.EntityId));
            },
        });
        Assert.That(initialized, Is.True, run.ToString);
        Assert.That(run.Passed, run.ToString);
        Assert.That(native!.BattleCharas.OccupiedSlots, Is.Zero);
        Assert.That(native.SpectatorCamera.Target, Is.Null);
        Assert.That(native.PlayerInput.SpectatorInput, Is.False);
    }
}
