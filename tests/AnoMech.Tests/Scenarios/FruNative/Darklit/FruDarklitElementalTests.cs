using AnoMech.Core.SimObjects;
#pragma warning disable CA1416
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.FruNative.Darklit;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruDarklitElementalTests
{
    private const int Elemental = 1;

    private static IEnumerable<int> HealerOffTankAndBothMeleeTethered()
        => Enumerable.Range(0, FruDarklitState.Patterns.Length).Where(i =>
        {
            var p = FruDarklitState.Patterns[i];
            return p.Healer == RegenHealer && p.Tank == OffTank
                && p.ChainRing.SequenceEqual([RegenHealer, OffTank, MeleeDpsA, MeleeDpsB]);
        });

    [TestCaseSource(nameof(HealerOffTankAndBothMeleeTethered))]
    public void TetheredCornersFollowTheMeleeWestLineup(int pattern)
    {
        var run = ScenarioRun.Execute(typeof(FruDarklitScenario), Elemental, pattern, new()
        {
            Overrides = o => { var x = (FruDarklitStateOverrides)o; x.Advanced = true; x.ExactPattern = pattern; },
            Probe = p =>
            {
                if (!p.Crossed(14.5f)) return;
                AssertCorner(p, RegenHealer, west: true, south: false);
                AssertCorner(p, MeleeDpsA, west: false, south: false);
                AssertCorner(p, OffTank, west: false, south: true);
                AssertCorner(p, MeleeDpsB, west: true, south: true);
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void UnswappedLineupRunsD1ToD4WestToEast()
    {
        var pattern = Enumerable.Range(0, FruDarklitState.Patterns.Length)
            .First(i => !FruDarklitState.Patterns[i].RequiresDpsSideSwap);
        float[] xs = [];
        ScenarioRun.Execute(typeof(FruDarklitScenario), Elemental, pattern, new()
        {
            Overrides = o => { var x = (FruDarklitStateOverrides)o; x.Advanced = true; x.ExactPattern = pattern; },
            Probe = p =>
            {
                if (p.Crossed(7.5f)) xs = [.. new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }.Select(r => p.Member(r)!.Position.X)];
            },
        });
        Assert.That(xs, Is.Ordered.Ascending);
        Assert.That(xs[0], Is.LessThan(0));
    }

    [TestCaseSource(nameof(AllPatterns))]
    [Category("Extended")]
    public void EveryPatternClears(int pattern)
    {
        var run = ScenarioRun.Execute(typeof(FruDarklitScenario), Elemental, pattern, new()
        {
            Overrides = o => { var x = (FruDarklitStateOverrides)o; x.Advanced = true; x.ExactPattern = pattern; x.EastWing = pattern % 2 == 0; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
    }

    private static IEnumerable<int> AllPatterns() => Enumerable.Range(0, FruDarklitState.Patterns.Length);

    private static void AssertCorner(ScenarioProbe p, PartyRole role, bool west, bool south)
    {
        var position = p.Member(role)!.Position;
        Assert.That(position.X < 0, Is.EqualTo(west), $"{role} at {position}");
        Assert.That(position.Z > 0, Is.EqualTo(south), $"{role} at {position}");
    }
}
