using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.TeaNative.BjCc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Core.Game.Planar;
using static AnoMech.Scenarios.TeaNative.TeaConstants;

namespace AnoMech.Tests;

public class ElementalBjCcTests
{
    private const int Elemental = 1;

    [Test]
    public void TheMainTankHoldsCruiseChaserAndTheOffTankBruteJustice()
    {
        var strat = new TeaBjCcElementalAi();
        Assert.That(strat.TankFor(Robot.CruiseChaser), Is.EqualTo(MainTank));
        Assert.That(strat.TankFor(Robot.BruteJustice), Is.EqualTo(OffTank));
    }

    [Test]
    public void LightningGoesFromADpsToTheOffTankToTheMainTankToH1()
    {
        var holders = new List<PartyRole?>();
        var scenario = new TeaBjCcScenario();
        var run = Execute(scenario, p =>
        {
            foreach (var at in new[] { 52.9f, 82.6f, 112.3f, 115f })
                if (p.Crossed(at)) holders.Add(Holder(p, StatusId.CompressedLightning));
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(holders, Is.EqualTo(new PartyRole?[] { scenario.LastState!.FirstLightning, OffTank, MainTank, RegenHealer }));
    }

    [Test]
    public void WaterIsSharedNorthThenSouthThenSouthEast()
    {
        var stacks = new List<(Vector2 At, PartyRole[] Party)>();
        var scenario = new TeaBjCcScenario();
        PartyRole? vulnerable = null;
        var run = Execute(scenario, p =>
        {
            foreach (var at in new[] { 52.9f, 82.6f, 112.4f })
            {
                if (!p.Crossed(at)) continue;
                var centre = Flat(p.Member(Holder(p, StatusId.CompressedWater)!.Value)!.Position);
                stacks.Add((centre, PerRole.All.Where(r => Vector2.Distance(Flat(p.Member(r)!.Position), centre) <= 8f).ToArray()));
                if (stacks.Count == 3) vulnerable = PerRole.All.Single(r => p.Member(r)!.HasStatus(StatusId.WaterResistanceDownIIP2));
            }
        });
        Assert.That(run.Passed, run.ToString);
        PartyRole[] dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var state = scenario.LastState!;
        Assert.That(stacks[0].At.Y, Is.LessThan(-10f));
        Assert.That(stacks[0].Party, Is.EquivalentTo(dps.Where(r => r != MeleeDpsA && r != state.FirstLightning).Append(state.FirstWater)));
        Assert.That(stacks[1].At.Y, Is.GreaterThan(10f));
        Assert.That(stacks[1].Party, Is.EquivalentTo(dps));
        Assert.That(stacks[2].At.X, Is.GreaterThan(4f));
        Assert.That(stacks[2].At.Y, Is.GreaterThan(4f));
        Assert.That(stacks[2].Party, Is.EquivalentTo(dps.Where(r => r != vulnerable).Append(ShieldHealer)));
    }

    public static IEnumerable<TestCaseData> EnumerationPairs()
    {
        PartyRole[] dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        for (var i = 0; i < 4; i++)
        for (var j = i + 1; j < 4; j++) yield return new TestCaseData(dps[i], dps[j]);
    }

    [TestCaseSource(nameof(EnumerationPairs))]
    public void TheMeleesSwapSidesOnlyWhenBothEnumerationsAreOnOne(PartyRole first, PartyRole second)
    {
        PartyRole[] west = [], east = [];
        var run = Execute(new TeaBjCcScenario(), p =>
        {
            if (!p.Crossed(68.6f)) return;
            var party = PerRole.All.Where(r => !r.IsTank()).ToArray();
            west = party.Where(r => p.Member(r)!.Position.X < 0f).ToArray();
            east = party.Where(r => p.Member(r)!.Position.X > 0f).ToArray();
        }, o =>
        {
            foreach (var role in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }) o.Enumeration[role] = role == first || role == second;
        });
        Assert.That(run.Passed, run.ToString);
        var swap = first == MeleeDpsA && second == PhysRangedDps || first == MeleeDpsB && second == CasterDps;
        Assert.That(west, Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps, swap ? MeleeDpsB : MeleeDpsA }));
        Assert.That(east, Is.EquivalentTo(new[] { ShieldHealer, CasterDps, swap ? MeleeDpsA : MeleeDpsB }));
    }

    [Test]
    public void ThePlasmaShieldFacesWestAndIsBroken()
    {
        Vector2? facing = null;
        var run = Execute(new TeaBjCcScenario(), p =>
        {
            if (p.Crossed(94f)) facing = Forward(p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == BNpcBaseId.PlasmaShield).Rotation);
            if (p.Crossed(100.5f)) Assert.That(p.World.Children.OfType<SimEnemy>().Any(e => e.BNpcBaseId == BNpcBaseId.CruiseChaser && e.HasStatus(StatusId.DamageUp)), Is.False);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(facing!.Value.X, Is.LessThan(-0.9f));
    }

    [Test]
    public void EverySeatClearsEveryFirstLightningAndChakramAxis([Values] PartyRole seat, [Range(0, 3)] int axis)
    {
        PartyRole[] dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var run = Execute(new TeaBjCcScenario(), null, o =>
        {
            o.ChakramAxis = axis;
            o.FirstLightning[dps[((int)seat + axis) % 4]] = true;
        }, seat);
        Assert.That(run.Passed, run.ToString);
    }

    // Two of the three walking up from the last Water stack used to round the line the same way and touch.
    [TestCase(1886349459, MeleeDpsA, MeleeDpsB, 1)]
    [TestCase(7300125, MeleeDpsB, null, null)]
    public void NobodyTouchesOnTheWayFromTheLastWaterToTheLine(int seed, PartyRole seat, PartyRole? lightning, int? axis)
    {
        var run = Execute(new TeaBjCcScenario(), null, o =>
        {
            if (axis is { } a) o.ChakramAxis = a;
            if (lightning is { } dps) o.FirstLightning[dps] = true;
        }, seat, seed);
        Assert.That(run.Passed, run.ToString);
    }

    private static PartyRole? Holder(ScenarioProbe p, ushort status)
        => PerRole.All.Where(r => p.Member(r)!.HasStatus(status)).Cast<PartyRole?>().SingleOrDefault();

    private static ScenarioRun Execute(TeaBjCcScenario scenario, Action<ScenarioProbe>? probe, Action<TeaBjCcStateOverrides>? overrides = null, PartyRole seat = MainTank, int? seed = null)
        => ScenarioRun.Execute(typeof(TeaBjCcScenario), Elemental, seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            PlayerRole = seat,
            Probe = probe,
            Overrides = o => overrides?.Invoke((TeaBjCcStateOverrides)o),
        });
}
