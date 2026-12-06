using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.LalaAnalysis;

namespace AnoMech.Tests;

public class LalaAnalysisTests
{
    // The four retail turns of the first kill: unseen side, multiplier, clockwise, turned side.
    [TestCase(Unseen.Front, 3, true, Unseen.Left)]
    [TestCase(Unseen.Right, 5, true, Unseen.Back)]
    [TestCase(Unseen.Back, 5, false, Unseen.Right)]
    [TestCase(Unseen.Left, 5, false, Unseen.Back)]
    public void TheUnseenSideTurnsAsInRetail(Unseen side, int multiplier, bool clockwise, Unseen turned)
        => Assert.That(LalaAnalysisState.Turned(side, multiplier, clockwise), Is.EqualTo(turned));

    [Test]
    public void TheBotsClearWithoutDamageDown([Values(0, 1)] int layout, [Range(1, 8)] int seed)
    {
        var downed = false;
        var run = ScenarioRun.Execute(typeof(LalaAnalysisScenario), 0, seed, new()
        {
            Overrides = o => ((LalaAnalysisStateOverrides)o).Layout = layout,
            Probe = p => downed |= LalaAnalysisState.Seats.Any(r => p.Member(r)?.HasStatus(AloaloConstants.StatusId.DamageDown) == true),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(downed, Is.False);
    }

    // A frozen player never turns their unseen side to the lights.
    [Test]
    public void NotTurningTakesDamageDown()
    {
        var downed = false;
        ScenarioRun.Execute(typeof(LalaAnalysisScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank,
            Takeovers = [new Takeover(10f, new Vector2(-3f, 0f), Facing: 0f)],
            Probe = p => downed |= p.Member(PartyRole.MainTank)?.HasStatus(AloaloConstants.StatusId.DamageDown) == true,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(downed);
    }
}
