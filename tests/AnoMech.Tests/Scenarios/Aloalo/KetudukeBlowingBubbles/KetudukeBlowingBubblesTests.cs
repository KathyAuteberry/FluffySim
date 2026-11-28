using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Aloalo;
using AnoMech.Scenarios.Aloalo.KetudukeBlowingBubbles;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class KetudukeBlowingBubblesTests
{
    private static readonly PartyRole[][] TargetPairs =
    [
        [MainTank, RegenHealer], [MainTank, PhysRangedDps], [RegenHealer, MeleeDpsA],
        [MeleeDpsA, PhysRangedDps], [MainTank, MeleeDpsA], [RegenHealer, PhysRangedDps],
    ];

    [Test]
    public void TheBotsClearEveryStackPairWithoutTouchingABubble([Range(0, 5)] int pair)
    {
        string? caught = null;
        var run = ScenarioRun.Execute(typeof(KetudukeBlowingBubblesScenario), 0, 3, new()
        {
            Overrides = o => ((KetudukeBlowingBubblesStateOverrides)o).StackTargets = TargetPairs[pair],
            Probe = p => caught ??= KetudukeBlowingBubblesState.Seats.Where(r => p.Member(r)?.HasStatus(AloaloConstants.StatusId.Bind) == true)
                .Select(r => $"{r} at {p.Member(r)!.Position} t={p.Time:F2}").FirstOrDefault(),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(caught, Is.Null);
    }

    [Test]
    public void StandingStillDiesToTheChasingPuddles()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeBlowingBubblesScenario), 0, 3, new()
        {
            PlayerRole = MainTank,
            Takeovers = [new Takeover(20f, new Vector2(0f, -15f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == MainTank && d.ActionId == AloaloConstants.ActionId.HydrobombPuddle), run.ToString);
    }

    [Test]
    public void ABubbleCatchesWhoeverStandsInItsLane()
    {
        var caught = false;
        ScenarioRun.Execute(typeof(KetudukeBlowingBubblesScenario), 0, 3, new()
        {
            PlayerRole = MainTank,
            Takeovers = [new Takeover(20f, new Vector2(0f, -7.5f))],
            Probe = p => caught |= p.Member(MainTank)?.HasStatus(AloaloConstants.StatusId.Bind) == true,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(caught);
    }
}
