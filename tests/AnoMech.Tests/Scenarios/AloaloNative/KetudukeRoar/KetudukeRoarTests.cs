using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.KetudukeRoar;

namespace AnoMech.Tests;

public class KetudukeRoarTests
{
    [Test]
    public void TheBotsClearEveryRoll([Values(0, 1)] int layout, [Range(0, 3)] int firstBubbled, [Values(1, 2)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(KetudukeRoarScenario), 0, seed, new()
        {
            Overrides = o =>
            {
                var overrides = (KetudukeRoarStateOverrides)o;
                overrides.Layout = layout;
                overrides.FirstBubbledZaratan = firstBubbled;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Inside, next to the north zaratan: whoever handles it turns its cleave onto the centre.
    [Test]
    public void StandingBetweenAZaratanAndTheCentreDiesToItsCleave()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeRoarScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.RegenHealer,
            Overrides = o => ((KetudukeRoarStateOverrides)o).Layout = 0,
            Takeovers = [new Takeover(41f, new Vector2(0f, -12f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.ActionId is AloaloConstants.ActionId.HundredLashings or AloaloConstants.ActionId.HundredLashingsLiftedHit), run.ToString);
    }
}
