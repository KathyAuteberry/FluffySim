using AnoMech.Scenarios.Uwu.Midruda;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuMidrudaTests
{
    private static IEnumerable<int> Pairs() => Enumerable.Range(0, UwuMidrudaState.CardinalPairs.Length);

    [TestCaseSource(nameof(Pairs))]
    public void TanksTakeBothMistralSongsForEverySisterPair(int pair)
    {
        var run = ScenarioRun.Execute(typeof(UwuMidrudaScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((UwuMidrudaStateOverrides)o).Sisters = pair,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AMainTankLeftOnGarudaDiesToWickedWheel()
        => Negative<UwuMidrudaScenario>(MainTank)
            .Overrides<UwuMidrudaStateOverrides>(o => o.Sisters = 0)
            .TeleportAt(UwuMidrudaScenario.WickedWheelAt, to: new(0f, -2.5f))
            .ShouldKill(ActionId.WickedWheelAwaken, MainTank);

    [Test]
    public void ThePartyBaitsTheFirstFeatherRainsInMeleeRangeSouthOfGaruda()
    {
        float? farthest = null;
        var run = ScenarioRun.Execute(typeof(UwuMidrudaScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (!p.Crossed(UwuMidrudaScenario.FirstFeatherRainAt - 0.05f)) return;
                var garuda = p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Garuda);
                farthest = new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }
                    .Max(r => System.Numerics.Vector3.Distance(p.Member(r)!.Position, garuda.Position) - garuda.HitboxRadius);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(farthest, Is.LessThanOrEqualTo(3f));
    }
}
