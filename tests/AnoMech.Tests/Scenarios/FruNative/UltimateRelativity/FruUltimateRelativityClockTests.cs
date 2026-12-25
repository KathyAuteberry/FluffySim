using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Tests;

public class FruUltimateRelativityClockTests
{
    private const ushort Clock = FruConstants.StatusId.RelativityClock;

    [TestCase(0)] [TestCase(1)]
    public void EveryPlayerCarriesTheOverheadClockUntilJustBeforeTheFinalDebuffs(int strat)
    {
        var checks = 0;
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), strat, 0, new()
        {
            Probe = p =>
            {
                var party = p.World.Party.ActiveMembers().ToArray();
                if (p.Crossed(13.5f)) { Assert.That(party.Any(m => m.HasStatus(Clock)), Is.False); checks++; }
                if (p.Crossed(14f))
                {
                    Assert.That(party, Has.Length.EqualTo(8));
                    foreach (var member in party)
                    {
                        var clock = member.FindStatus(Clock);
                        Assert.That(clock, Is.Not.Null);
                        Assert.That(clock!.Snapshot.NativePresentation, Is.True);
                        Assert.That(clock.RemainingTime, Is.EqualTo(41.83f).Within(0.1f));
                    }
                    checks++;
                }
                if (p.Crossed(55.5f)) { Assert.That(party.All(m => m.HasStatus(Clock)), Is.True); checks++; }
                if (p.Crossed(56.2f)) { Assert.That(party.Any(m => m.HasStatus(Clock)), Is.False); checks++; }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(4));
    }

    [Test]
    public void LeavingMidwayClearsTheClock()
    {
        SimCharacter[] party = [];
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), 0, 0, new()
        {
            StopAt = 20,
            Probe = p =>
            {
                if (p.Crossed(19f)) party = p.World.Party.ActiveMembers().Where(m => m.HasStatus(Clock)).ToArray();
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(party, Has.Length.EqualTo(8));
        Assert.That(party.Any(m => m.HasStatus(Clock)), Is.False);
    }
}
