#pragma warning disable CA1416
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative.Strength1;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.DsrNative.Sanctity1;
using AnoMech.Scenarios.DsrNative.Sanctity2;

namespace AnoMech.Tests;

public class DsrPracticeLifecycleTests
{
    private static IEnumerable<TestCaseData> Runs()
    {
        Type[] scenarios = [typeof(DsrStrength1Scenario), typeof(DsrStrength2Scenario),
            typeof(DsrSanctity1Scenario), typeof(DsrSanctity2Scenario)];
        return from scenario in scenarios
               from role in Enum.GetValues<PartyRole>()
               from difficulty in new[] { BotDifficulty.Easy, BotDifficulty.Hard }
               select new TestCaseData(scenario, role, difficulty);
    }

    [TestCaseSource(nameof(Runs))]
    public void EverySeatClearsWithDelayedNativeActorsAndReleasesThem(Type type, PartyRole role, BotDifficulty difficulty)
    {
        FakeGame? native = null;
        var run = ScenarioRun.Execute(type, 0, 2300 + (int)role * 13, new()
        {
            PlayerRole = role, BotDifficulty = difficulty,
            ShowSimulatedParty = (int)role % 2 == 0,
            ConfigureNative = f =>
            {
                native = f;
                f.BattleCharas.PacketSpawnDelayFrames = 5;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(native!.BattleCharas.OccupiedSlots, Is.Zero);
    }

    [TestCase(typeof(DsrStrength1Scenario), 0f)]
    [TestCase(typeof(DsrStrength2Scenario), 0f)]
    [TestCase(typeof(DsrSanctity1Scenario), 0f)]
    [TestCase(typeof(DsrSanctity2Scenario), 1.5f)]
    public void EveryStartAndRestartPutsThePlayerWhereTheMechanicBeginsSoTheWaitIsShort(Type type, float wait)
    {
        const PartyRole seat = PartyRole.ShieldHealer;
        var scenario = (IScenario)Activator.CreateInstance(type)!;
        var start = scenario.StartPlacement(seat)!.Value.Position;
        Vector3? first = null, wandered = null, after = null;
        ScenarioRun.Execute(type, 0, 1, new()
        {
            ScenarioFactory = () => scenario, PlayerRole = seat, WriteArtifactsOnFailure = false, StopWhen = _ => after is not null,
            Probe = p =>
            {
                var player = p.Member(seat)!;
                first ??= player.Position;
                if (wandered is null && p.Time > 2f)
                {
                    player.SetPosition((wandered = new(-12, 0, 5)).Value);
                    p.Game.Restart();
                }
                else if (wandered is not null && p.Time < 1f) after ??= player.Position;
            },
        });

        Assert.That(scenario.LeadInSeconds, Is.EqualTo(wait));
        Assert.That(Vector3.Distance(first!.Value, start), Is.LessThan(.1f));
        Assert.That(Vector3.Distance(after!.Value, start), Is.LessThan(.1f));
    }
}
