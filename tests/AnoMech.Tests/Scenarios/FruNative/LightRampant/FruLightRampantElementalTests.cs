using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.FruNative.LightRampant;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruLightRampantElementalTests
{
    private const int Elemental = 1;

    private static IEnumerable<TestCaseData> Variants()
        => from pair in Enumerable.Range(0, FruLightRampantState.PuddlePairs.Count)
           from spread in new[] { false, true }
           from north in new[] { false, true }
           select new TestCaseData(pair, spread, north);

    [TestCaseSource(nameof(Variants))]
    public void EveryVariantClears(int pair, bool spread, bool north)
    {
        var run = ScenarioRun.Execute(typeof(FruLightRampantScenario), Elemental, pair, new()
        {
            Overrides = o =>
            {
                var x = (FruLightRampantStateOverrides)o;
                x.PuddlePair = pair; x.Spread = spread; x.NorthOrbFirst = north; x.WeightEdge = pair % 6;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void D1AndD3PuddlesMatchTheRecordedClear()
    {
        var pair = FruLightRampantState.PuddlePairs.ToList().IndexOf((MeleeDpsA, PhysRangedDps));
        (PartyRole Role, int Tower)[] towers =
            [(RegenHealer, 2), (ShieldHealer, 1), (MainTank, 0), (OffTank, 5), (CasterDps, 4), (MeleeDpsB, 3)];
        var run = ScenarioRun.Execute(typeof(FruLightRampantScenario), Elemental, pair, new()
        {
            Overrides = o => ((FruLightRampantStateOverrides)o).PuddlePair = pair,
            Probe = p =>
            {
                if (p.Crossed(17.4f))
                {
                    Assert.That(p.Member(MeleeDpsA)!.Position.X, Is.LessThan(-5f));
                    Assert.That(p.Member(PhysRangedDps)!.Position.X, Is.GreaterThan(5f));
                }
                if (p.Crossed(19.1f))
                    foreach (var (role, tower) in towers)
                        Assert.That(Vector3.Distance(p.Member(role)!.Position, FruLightRampantScenario.OuterTowers[tower]), Is.LessThan(.5f), role.ToString());
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
