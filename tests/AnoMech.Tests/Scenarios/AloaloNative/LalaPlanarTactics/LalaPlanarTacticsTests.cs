using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.LalaPlanarTactics;

namespace AnoMech.Tests;

public class LalaPlanarTacticsTests
{
    [Test]
    public void TheMinesLeaveOutTheRolledCorner([Values(0, 1, 2)] int corner)
    {
        var state = new LalaPlanarTacticsState(new Rng(1), new() { MissingCorner = corner });
        var missing = LalaPlanarTacticsState.Turn(new Vector2(-8f, -8f), LalaPlanarTacticsState.MissingCornerTurns[corner]);
        Assert.That(state.Mines, Has.Count.EqualTo(8));
        Assert.That(state.Mines, Does.Not.Contain(missing));
        Assert.That(state.Stacks.Values.OrderBy(v => v), Is.EqualTo(new[] { 1, 2, 2, 3 }));
    }

    [Test]
    public void TheBotsClearEveryCorner([Values(0, 1, 2)] int corner, [Range(1, 8)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(LalaPlanarTacticsScenario), 0, seed, new()
        {
            Overrides = o => ((LalaPlanarTacticsStateOverrides)o).MissingCorner = corner,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheBotsSpendEveryMine([Values(0, 1, 2)] int corner)
    {
        LalaPlanarTacticsScenario? scenario = null;
        var run = ScenarioRun.Execute(typeof(LalaPlanarTacticsScenario), 0, 4, new()
        {
            Overrides = o => ((LalaPlanarTacticsStateOverrides)o).MissingCorner = corner,
            ScenarioFactory = () => scenario = new LalaPlanarTacticsScenario(),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario!.MinesSetOff, Is.EqualTo(8));
    }

    [Test]
    public void MarchingPastTheMinesDies()
    {
        var run = ScenarioRun.Execute(typeof(LalaPlanarTacticsScenario), 0, 3, new()
        {
            PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(16f, new Vector2(-16f, -16f), Facing: 0f)],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }
}
