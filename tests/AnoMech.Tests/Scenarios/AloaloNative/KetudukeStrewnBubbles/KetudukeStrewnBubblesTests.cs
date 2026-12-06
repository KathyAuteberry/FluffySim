using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.KetudukeStrewnBubbles;

namespace AnoMech.Tests;

public class KetudukeStrewnBubblesTests
{
    // The first retail run: the north half's first lines took the 5 and -15 columns, the south half's 15 and -5.
    [Test]
    public void TheLinesMatchTheFirstRetailRun()
    {
        var state = new KetudukeStrewnBubblesState(new Rng(1), new() { NorthFirstEast = true, Sideways = false });
        Assert.That(state.Wave(0).Select(l => l.Origin), Is.EquivalentTo(new[]
            { new Vector2(5f, -20f), new Vector2(-15f, -20f), new Vector2(-5f, 20f), new Vector2(15f, 20f) }));
        Assert.That(state.Wave(1).Select(l => l.Origin), Is.EquivalentTo(new[]
            { new Vector2(-5f, -20f), new Vector2(15f, -20f), new Vector2(5f, 20f), new Vector2(-15f, 20f) }));
    }

    [Test]
    public void TheBotsClearEveryVariant([Values(false, true)] bool northFirstEast, [Values(false, true)] bool circleFirst, [Values(false, true)] bool sideways)
    {
        var run = ScenarioRun.Execute(typeof(KetudukeStrewnBubblesScenario), 0, 5, new()
        {
            Overrides = o =>
            {
                var overrides = (KetudukeStrewnBubblesStateOverrides)o;
                overrides.NorthFirstEast = northFirstEast;
                overrides.CircleFirst = circleFirst;
                overrides.Sideways = sideways;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StayingOnTheFirstSpotDies()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeStrewnBubblesScenario), 0, 5, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o =>
            {
                var overrides = (KetudukeStrewnBubblesStateOverrides)o;
                overrides.NorthFirstEast = true;
                overrides.CircleFirst = true;
                overrides.Sideways = false;
            },
            Takeovers = [new Takeover(20f, new Vector2(-2.5f, -16f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }
}
