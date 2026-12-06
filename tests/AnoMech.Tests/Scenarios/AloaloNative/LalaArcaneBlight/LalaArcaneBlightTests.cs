using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;

namespace AnoMech.Tests;

public class LalaArcaneBlightTests
{
    // Every retail blight: side, multiplier, clockwise, the cleave's facing in degrees.
    [TestCase(0, false, true, -90)]
    [TestCase(3, false, true, 180)]
    [TestCase(0, false, false, 90)]
    [TestCase(2, false, true, 0)]
    [TestCase(1, true, false, 90)]
    [TestCase(2, true, true, 180)]
    [TestCase(1, false, true, 90)]
    [TestCase(0, true, true, 90)]
    [TestCase(1, true, true, -90)]
    public void TheConeLandsWhereRetailCleaved(int side, bool timesFive, bool clockwise, int degrees)
    {
        var state = new LalaArcaneBlightState(new Rng(1), new() { Side = side, TimesFive = timesFive, Clockwise = clockwise });
        var facing = new Vector2(MathF.Sin(state.ConeFacing), MathF.Cos(state.ConeFacing));
        var expected = new Vector2(MathF.Sin(degrees * MathF.PI / 180f), MathF.Cos(degrees * MathF.PI / 180f));
        Assert.That(Vector2.Distance(facing, expected), Is.LessThan(0.01f));
    }

    [Test]
    public void TheBotsClearEveryRoll([Range(0, 3)] int side, [Values(false, true)] bool timesFive, [Values(false, true)] bool clockwise)
    {
        var run = ScenarioRun.Execute(typeof(LalaArcaneBlightScenario), 0, 1, new()
        {
            Overrides = o =>
            {
                var overrides = (LalaArcaneBlightStateOverrides)o;
                overrides.Side = side;
                overrides.TimesFive = timesFive;
                overrides.Clockwise = clockwise;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Standing in the quarter of the side's own cleave before the turns.
    [Test]
    public void StandingWhereTheSidePointsBeforeTheTurnDies()
    {
        var run = ScenarioRun.Execute(typeof(LalaArcaneBlightScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o =>
            {
                var overrides = (LalaArcaneBlightStateOverrides)o;
                overrides.Side = 1;
                overrides.TimesFive = false;
                overrides.Clockwise = true;
            },
            Takeovers = [new Takeover(15f, new Vector2(0f, 8f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == AloaloConstants.LalaActionId.ArcaneBlightCone), run.ToString);
    }
}
