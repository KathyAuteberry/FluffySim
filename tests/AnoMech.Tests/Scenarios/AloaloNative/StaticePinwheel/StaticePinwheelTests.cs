using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.StaticeDartboard;
using AnoMech.Scenarios.AloaloNative.StaticePinwheel;

namespace AnoMech.Tests;

public class StaticePinwheelTests
{
    [Test]
    public void EachHomingSpotSitsOnTheColourItCancels([Range(0, 2)] int colour)
    {
        Assert.That(StaticeDartboardState.Colour(StaticePinwheelState.HomingSpots[colour]), Is.EqualTo(colour));
    }

    // Retail: walls from 300°, 60° and 180°, turning counter-clockwise; nine steps later one stood at 150°.
    [Test]
    public void ACounterClockwiseWallTurnsTenDegreesAStep()
    {
        var state = new StaticePinwheelState(new Rng(1), new() { WallOffset = 60, Clockwise = false });
        Assert.That(state.Scorches(new Vector2(MathF.Sin(150f * MathF.PI / 180f), MathF.Cos(150f * MathF.PI / 180f)) * 15f, 9), Is.True);
        Assert.That(state.Scorches(new Vector2(0f, 3f), 9), Is.False);
    }

    [Test]
    public void TheBotsClearEveryVariantWithoutTouchingTheFire([Values(0, 30, 60, 90)] int offset, [Values(false, true)] bool clockwise, [Range(0, 2)] int forbidden, [Values(1, 2)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(StaticePinwheelScenario), 0, seed * 13 + offset + forbidden, new()
        {
            Overrides = o =>
            {
                var overrides = (StaticePinwheelStateOverrides)o;
                overrides.WallOffset = offset;
                overrides.Clockwise = clockwise;
                overrides.Forbidden = forbidden;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Warnings.Where(w => w.Contains("walked into a fire wall")), Is.Empty, run.ToString);
    }

    [Test]
    public void StayingInTheMiddleFailsSomething()
    {
        var run = ScenarioRun.Execute(typeof(StaticePinwheelScenario), 0, 4, new()
        {
            PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(10f, new Vector2(0f, -2f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths, Is.Not.Empty, run.ToString);
    }
}
