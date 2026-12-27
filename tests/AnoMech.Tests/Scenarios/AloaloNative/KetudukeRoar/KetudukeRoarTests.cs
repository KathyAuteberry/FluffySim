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

    [Test]
    public void TheDebuffsLiftAndBindAtEveryFrameRate([Values(30, 45, 60, 75, 90, 120, 144, 240)] int framesPerSecond)
    {
        KetudukeRoarScenario? scenario = null;
        var held = false;
        ScenarioRun.Execute(typeof(KetudukeRoarScenario), 0, 1, new()
        {
            FrameSeconds = 1f / framesPerSecond,
            GodMode = true,
            ScenarioFactory = () => scenario = new KetudukeRoarScenario(),
            Probe = p =>
            {
                if (!p.Crossed(42.6f)) return;
                held = true;
                foreach (var role in scenario!.LastState!.Bubbles)
                    Assert.That(p.Member(role)!.HasStatus(AloaloConstants.StatusId.BubbleNet), $"{role} is not lifted");
                foreach (var role in scenario.LastState.Fetters)
                    Assert.That(p.Member(role)!.HasStatus(AloaloConstants.StatusId.Bind), $"{role} is not bound");
            },
            StopAt = 42.6f + 0.5f,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(held, "The run ended before the debuffs ran out");
    }
}
