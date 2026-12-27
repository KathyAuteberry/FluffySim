using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.GravenImage3;

namespace AnoMech.Tests;

public class DmuGravenImage3Tests
{
    private static IEnumerable<TestCaseData> ForcedVariants()
    {
        for (var strat = 0; strat < 3; strat++)
        for (var bits = 0; bits < 64; bits++)
            yield return new TestCaseData(strat, bits).SetName($"DmuGravenImage3 strategy {strat} variant {bits:B6}");
    }

    // The bots chain every confused player through all 16 paddles and live through the chase.
    [TestCaseSource(nameof(ForcedVariants))]
    public void EveryForcedVariantClearsAndResolvesEveryPaddle(int strat, int bits)
    {
        var scenario = new DmuGravenImage3Scenario();
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), strat, 3000 + bits, new()
        {
            ScenarioFactory = () => scenario,
            Overrides = o =>
            {
                var overrides = (DmuGravenImage3StateOverrides)o;
                overrides.DpsIdentical = (bits & 1) != 0;
                overrides.DpsConfused = (bits & 2) != 0;
                overrides.AveMaria = (bits & 4) != 0;
                overrides.FireLie = (bits & 8) != 0;
                overrides.FireStackMarkers = (bits & 16) != 0;
                overrides.ThunderLie = (bits & 32) != 0;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That((scenario.ArrowsDropped, scenario.ArrowsLost, scenario.ArrowsResolved), Is.EqualTo((16, 0, 16)), run.ToString);
    }

    // A confused local player rides their whole chain: the paddle, not the chase, decides when
    // they move on, and the carry is their own client's move.
    [TestCase(PartyRole.MainTank)] [TestCase(PartyRole.RegenHealer)]
    public void AConfusedPlayerRidesEveryPaddleOfTheirChain(PartyRole human)
    {
        var scenario = new DmuGravenImage3Scenario();
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, 12, new()
        {
            PlayerRole = human, ScenarioFactory = () => scenario,
            Overrides = o => ((DmuGravenImage3StateOverrides)o).DpsConfused = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario.Rides.GetValueOrDefault(human), Is.EqualTo(4), run.ToString);
        Assert.That(scenario.ArrowsResolved, Is.EqualTo(16), run.ToString);
    }

    // Each paddle puts its rider 6 y on, and a ride lands on the next paddle once the 1 s Bind ends.
    [TestCase(false)] [TestCase(true)]
    public void ChainedWarpsAreSixYardsAndOneSecondApart(bool dpsConfused)
    {
        var scenario = new DmuGravenImage3Scenario();
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, 21, new()
        {
            ScenarioFactory = () => scenario,
            Overrides = o => ((DmuGravenImage3StateOverrides)o).DpsConfused = dpsConfused,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario.Warps.Select(w => w.Length).ToList(), Has.Count.EqualTo(16).And.All.InRange(5.99f, 6.01f), run.ToString);
        var gaps = scenario.Warps.GroupBy(w => w.Role).SelectMany(g => g.Zip(g.Skip(1), (a, b) => b.Time - a.Time)).ToList();
        Assert.That(gaps, Has.Count.EqualTo(12).And.All.InRange(0.95f, 1.15f), run.ToString);
    }

    [Test]
    public void ATurnedPairGoesToTheQuadrantItsArrowsName()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.West, Arrow.North, true)), Is.EqualTo((new Vector2(-6f, -13f), new Vector2(-6f, -7f))));
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.West, Arrow.North, false)), Is.EqualTo((new Vector2(-6f, -7f), new Vector2(-6f, -13f))));
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.North, Arrow.East, true)).Early, Is.EqualTo(new Vector2(13f, -6.5f)));
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.East, Arrow.South, true)).Early, Is.EqualTo(new Vector2(6f, 12.5f)));
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.South, Arrow.West, true)).Early, Is.EqualTo(new Vector2(-13f, 6f)));
            Assert.That(DmuGravenImage3State.DropSpots(new(Arrow.South, Arrow.South, true)).Early.X, Is.EqualTo(-13f), "a pair of south arrows goes north-west");
        });
    }

    [Test]
    public void TheElementalBoxKeepsEachPairsQuadrantAndPutsTheTurnedArrowOnTheWaymark()
    {
        foreach (var first in Enum.GetValues<Arrow>())
        foreach (var turned in new[] { false, true })
        foreach (var early in new[] { false, true })
        {
            var pair = new ArrowPair(first, turned ? DmuGravenImage3State.Clockwise(first) : first, early);
            var mana = DmuGravenImage3State.DropSpots(pair);
            var elemental = DmuGravenImage3ElementalAi.FilipinoBoxSpots(pair);
            Assert.That(Vector2.Distance(mana.Early, elemental.Early), Is.LessThan(1.5f), $"{pair}");
            Assert.That(Vector2.Distance(mana.Late, elemental.Late), Is.LessThan(1.5f), $"{pair}");
            if (turned) Assert.That(Vector2.Abs(early ? elemental.Late : elemental.Early), Is.EqualTo(new Vector2(6f, 6f)), $"{pair}");
        }
    }

    [Test]
    public void UptimeSpreadsPutOneMeleeOnKefkaAndStacksShareHisLane()
    {
        PartyRole[] melee = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
        foreach (var southeast in new[] { false, true })
        foreach (var firstPair in new[] { false, true })
        {
            var thunder = new ThunderRoll(false, southeast, firstPair);
            Assert.That(melee.Count(r => DmuGravenImage3ElementalUptimeAi.UptimeSpot(r, thunder, stacks: false).Length() < 3f), Is.EqualTo(1), $"{thunder}");
            var dps = DmuGravenImage3ElementalUptimeAi.UptimeSpot(PartyRole.MeleeDpsA, thunder, stacks: true);
            var supports = DmuGravenImage3ElementalUptimeAi.UptimeSpot(PartyRole.MainTank, thunder, stacks: true);
            Assert.That((dps.Y < 0f, supports.Y > 0f, dps.X < 0f, supports.X > 0f), Is.EqualTo((true, true, southeast, southeast)), $"{thunder}");
        }
    }

    [Test]
    public void TurnedArrowsAreAlwaysAQuarterTurnClockwise()
    {
        var state = new DmuGravenImage3State(new Rng(5), new DmuGravenImage3StateOverrides());
        foreach (var pair in state.Arrows8.Values.Where(p => !p.Identical))
            Assert.That(pair.Second, Is.EqualTo(DmuGravenImage3State.Clockwise(pair.First)));
    }

    [Test]
    public void FacingTheWrongWayForAveMariaGivesDamageDown()
    {
        var damageDown = false;
        var run = ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, 6, new()
        {
            PlayerRole = PartyRole.CasterDps, StopAt = 43f,
            Overrides = o => ((DmuGravenImage3StateOverrides)o).AveMaria = true,
            Takeovers = [new(41.2f, null, Facing: 0f)],
            Probe = p =>
            {
                if (p.Crossed(42.5f)) damageDown = p.Member(PartyRole.CasterDps)!.HasStatus(DmuConstants.StatusId.DamageDown);
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(damageDown, Is.True, run.ToString);
    }

    [Test]
    public void KefkaFollowsHisTankOnlyBetweenTeleTrouncingAndGravenImage()
    {
        var scenario = new DmuGravenImage3Scenario();
        var facing = new Dictionary<float, float>();
        ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank, ScenarioFactory = () => scenario, StopAt = 40f, GodMode = true,
            Takeovers = [new(5f, new Vector2(8f, 0f)), new(16f, new Vector2(0f, 8f))],
            Probe = p =>
            {
                foreach (var at in new[] { 9.5f, 11f, 30f, 38f })
                    if (p.Crossed(at)) facing[at] = scenario.LastState!.Objects.Kefka!.Rotation;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.Multiple(() =>
        {
            Assert.That(MathF.Cos(facing[9.5f] - MathF.PI), Is.GreaterThan(0.99f), "north until Tele-trouncing is over");
            Assert.That(MathF.Cos(facing[11f] - MathF.PI / 2f), Is.GreaterThan(0.99f), "on his tank in the east");
            Assert.That(facing[30f], Is.EqualTo(facing[11f]).Within(0.01f), "held while the tank moves");
            Assert.That(MathF.Cos(facing[38f] - MathF.PI), Is.GreaterThan(0.99f), "north for the last Mystery Magic");
        });
    }

    [Test]
    public void SleepAndConfusionStartAndEndTogether()
    {
        var on = new Dictionary<ushort, float>();
        var off = new Dictionary<ushort, float>();
        ScenarioRun.Execute(typeof(DmuGravenImage3Scenario), 0, 1, new()
        {
            StopAt = 36f,
            Probe = p =>
            {
                foreach (var status in new[] { DmuConstants.StatusId.Sleep, DmuConstants.StatusId.Confused })
                {
                    var shown = PerRole.All.Any(r => p.Member(r)!.FindStatus(status) is { Hidden: false });
                    if (shown) on.TryAdd(status, p.Time);
                    else if (on.ContainsKey(status)) off.TryAdd(status, p.Time);
                }
            },
        });
        Assert.That(on[DmuConstants.StatusId.Sleep], Is.EqualTo(on[DmuConstants.StatusId.Confused]).Within(0.1f));
        Assert.That(off[DmuConstants.StatusId.Sleep], Is.EqualTo(off[DmuConstants.StatusId.Confused]).Within(0.1f));
    }
}
