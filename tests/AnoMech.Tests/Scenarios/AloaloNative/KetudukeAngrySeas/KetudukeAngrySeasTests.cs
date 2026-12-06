using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.KetudukeAngrySeas;

namespace AnoMech.Tests;

public class KetudukeAngrySeasTests
{
    [Test]
    public void TheBotsClear([Range(1, 6)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(KetudukeAngrySeasScenario), 0, seed);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheWavesPushEveryoneTwelveYalmsToTheirSide()
    {
        float before = 0f, after = 0f;
        ScenarioRun.Execute(typeof(KetudukeAngrySeasScenario), 0, 1, new()
        {
            Probe = p =>
            {
                if (p.Crossed(16.0f)) before = p.Member(PartyRole.MainTank)!.Position.X;
                if (p.Crossed(18.2f)) after = p.Member(PartyRole.MainTank)!.Position.X;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(after - before, Is.EqualTo(-KetudukeAngrySeasState.Push).Within(0.5f));
    }

    // Beside D2 on the east side: the waves carry both to the same edge, into each other's spread.
    [Test]
    public void StandingBesideAnotherPlayerDiesToTheSpread()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeAngrySeasScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(15f, new Vector2(5f, -18f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.ActionId == AloaloConstants.ActionId.HydrobulletHit), run.ToString);
    }
}
