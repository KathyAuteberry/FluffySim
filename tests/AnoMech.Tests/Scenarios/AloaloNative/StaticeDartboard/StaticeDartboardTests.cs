using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.StaticeDartboard;

namespace AnoMech.Tests;

public class StaticeDartboardTests
{
    // Retail: lit east bomb of the C-E-SW triangle, three rounds, burst at E, C and W; lit south-east of
    // W-SE-N, three rounds, burst at SE, N and SW.
    [TestCase(1, 3, new[] { 0, 2, 5 })]
    [TestCase(4, 3, new[] { 1, 3, 4 })]
    public void TheDanceMovesEachCornerClockwisePerRound(int round0, int rounds, int[] expected)
    {
        int[] triangle = round0 == 1 ? [0, 2, 4] : [5, 3, 1];
        Assert.That(triangle.Select(b => StaticeDartboardState.Danced(b, rounds)), Is.EquivalentTo(expected));
    }

    [Test]
    public void TheColoursRunFromSouthAndShiftInside()
    {
        Assert.That(StaticeDartboardState.Colour(new Vector2(1f, 16f)), Is.EqualTo(0));
        Assert.That(StaticeDartboardState.Colour(new Vector2(16f, 8f)), Is.EqualTo(2));
        Assert.That(StaticeDartboardState.Colour(new Vector2(1f, 6f)), Is.EqualTo(2));
    }

    [Test]
    public void TheBotsClearEveryVariant([Values(false, true)] bool stackFirst, [Values(false, true)] bool eastFirst, [Values(3, 4)] int rounds, [Range(1, 6)] int slice)
    {
        var run = ScenarioRun.Execute(typeof(StaticeDartboardScenario), 0, slice * 7 + rounds, new()
        {
            Overrides = o =>
            {
                var overrides = (StaticeDartboardStateOverrides)o;
                overrides.StackFirst = stackFirst;
                overrides.EastBalloonFirst = eastFirst;
                overrides.DanceRounds = rounds;
                overrides.SafeSlice = slice;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StandingStillThroughTheBalloonsDies()
    {
        var run = ScenarioRun.Execute(typeof(StaticeDartboardScenario), 0, 2, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((StaticeDartboardStateOverrides)o).SafeSlice = 1,
            Takeovers = [new Takeover(45f, new Vector2(0f, 6f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }
}
