using AnoMech.Scenarios;
using AnoMech.Scenarios.UwuNative.Predation;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

public class UwuPredationTests
{
    private static readonly DirectionEnum[] Intercardinals = [DirectionEnum.NE, DirectionEnum.SE, DirectionEnum.SW, DirectionEnum.NW];
    private static readonly DirectionEnum[] Cardinals = [DirectionEnum.N, DirectionEnum.E, DirectionEnum.S, DirectionEnum.W];

    [Test]
    public void TheBotsClearEveryBossLayout([Range(0, 3)] int garuda, [Range(0, 3)] int titan, [Values(false, true)] bool titanRight, [Range(0, 3)] int ultima)
    {
        var ifrit = Intercardinals[(ultima + 2) % 4];
        var run = ScenarioRun.Execute(typeof(UwuPredationScenario), 0, garuda * 97 + titan * 13 + ultima, new()
        {
            Overrides = o =>
            {
                var overrides = (UwuPredationStateOverrides)o;
                overrides.Garuda = Intercardinals[garuda];
                overrides.Titan = Cardinals[titan];
                overrides.TitanOffsetRight = titanRight;
                overrides.Ultima = Intercardinals[ultima];
                overrides.Ifrit = ifrit;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ThePartyTakesTheAfterburnBetweenTheRunesInEveryLayout()
    {
        FakeGame.Install();
        var taken = 0;
        var layouts = 0;
        foreach (var garuda in Intercardinals)
        foreach (var titan in Cardinals)
        foreach (var right in new[] { false, true })
        foreach (var ultima in Intercardinals)
        {
            var state = new UwuPredationState(new Rng(1), new()
            {
                Garuda = garuda, Titan = titan, TitanOffsetRight = right, Ultima = ultima,
                Ifrit = Intercardinals[(System.Array.IndexOf(Intercardinals, ultima) + 2) % 4],
            });
            layouts++;
            if (UwuPredationAi.TakesTheAfterburn(new UwuPredationAi().SecondSetSpot(state))) taken++;
        }
        Assert.That(taken, Is.EqualTo(layouts));
    }
}
