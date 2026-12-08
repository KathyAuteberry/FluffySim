using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeTyphoon;

namespace AnoMech.Tests;

public class KetudukeFlukeTyphoonTests
{
    [Test]
    public void TheBotsClear([Range(1, 6)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeTyphoonScenario), 0, seed);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheTyphoonCarriesTheBubbleRiderAcross()
    {
        var x = 0f;
        ScenarioRun.Execute(typeof(KetudukeFlukeTyphoonScenario), 0, 1, new()
        {
            Probe = p => { if (p.Crossed(23.85f)) x = p.Member(PartyRole.PhysRangedDps)!.Position.X; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(x, Is.EqualTo(KetudukeFlukeTyphoonState.Bubbles[5].X + KetudukeFlukeTyphoonState.Push).Within(1f));
    }

    // Nobody takes the healer's middle-east tower: it bursts on everyone.
    [Test]
    public void AnUnsoakedTowerWipes()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeTyphoonScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.RegenHealer,
            Takeovers = [new Takeover(20f, new Vector2(-3f, -2f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.ActionId == AloaloConstants.ActionId.BigBurst), run.ToString);
    }
}
