using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.StaticePresentBox;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

namespace AnoMech.Tests;

public class StaticePresentBoxTests
{
    [Test]
    public void EverySpotDodgesTheRingsAndTheLitBombs([Range(0, 7)] int pattern)
    {
        var (a, b, _, _, _) = StaticePresentBoxState.Patterns[pattern];
        var state = new StaticePresentBoxState(new Rng(pattern), new() { Pattern = pattern });
        Vector2[] spots = [state.ClawSpot, state.MissileSpot(0), state.MissileSpot(1)];
        foreach (var spot in spots)
        {
            Assert.That(StaticePresentBoxState.Staffs.Min(s => Vector2.Distance(s, spot)), Is.GreaterThan(12f), $"{spot} is in a ring");
            Assert.That(new[] { 0, a, b }.Min(i => Vector2.Distance(StaticeTrickReloadState.Bombs[i], spot)), Is.GreaterThan(12f), $"{spot} is in a burst");
        }
        Assert.That(Vector2.Distance(spots[1], spots[2]), Is.GreaterThan(StaticePresentBoxScenario.ChainsBreakAt));
        Assert.That(Vector2.Distance(spots[0], spots[1]), Is.GreaterThan(20f));
        Assert.That(Vector2.Distance(spots[0], spots[2]), Is.GreaterThan(20f));
    }

    // Retail, missiles east and west with the C-E-SE triangle lit: the missile from the east chased a
    // player to the south-west rim, the one from the west a player to the north-north-east rim.
    [Test]
    public void EachMissilePlayerTakesTheSpotAwayFromTheirMissile()
    {
        var state = new StaticePresentBoxState(new Rng(1), new() { Pattern = 4, MissilesOnX = true });
        Assert.That(state.MissileSpot(0).X, Is.LessThan(0f));
        Assert.That(state.MissileSpot(1).X, Is.GreaterThan(0f));
    }

    [Test]
    public void TheBotsClearEveryVariant([Range(0, 7)] int pattern, [Values(false, true)] bool clawsOnX, [Values(false, true)] bool missilesOnX, [Values(1, 2)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(StaticePresentBoxScenario), 0, seed * 31 + pattern, new()
        {
            Overrides = o =>
            {
                var overrides = (StaticePresentBoxStateOverrides)o;
                overrides.Pattern = pattern;
                overrides.ClawsOnX = clawsOnX;
                overrides.MissilesOnX = missilesOnX;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StandingStillLetsTheAddsCatchYou()
    {
        var run = ScenarioRun.Execute(typeof(StaticePresentBoxScenario), 0, 3, new()
        {
            PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(11f, new Vector2(0f, -2f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }
}
