using AnoMech.Scenarios.UwuNative.Midruda;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.Friction;

namespace AnoMech.Tests;

public class UwuMidrudaTests
{
    private static IEnumerable<int> Pairs() => Enumerable.Range(0, UwuMidrudaState.CardinalPairs.Length);

    // Each tank blocks its sister on her own cardinal, so her tornado lands there and not on the party.
    [TestCaseSource(nameof(Pairs))]
    public void TanksTakeBothMistralSongsOnTheSistersCardinals(int pair)
    {
        var tankBearings = new List<float>();
        var run = ScenarioRun.Execute(typeof(UwuMidrudaScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((UwuMidrudaStateOverrides)o).Sisters = pair,
            Probe = p =>
            {
                if (!p.Crossed(UwuMidrudaScenario.MistralSongAt)) return;
                foreach (var tank in new[] { MainTank, OffTank })
                {
                    var at = p.Member(tank)!.Position;
                    tankBearings.Add((float.RadiansToDegrees(float.Atan2(at.X, -at.Z)) + 360f) % 360f);
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        var (chirada, suparna) = UwuMidrudaState.CardinalPairs[pair];
        Assert.That(tankBearings.Select(b => (int)MathF.Round(b / 90f) % 4 * 90).OrderBy(b => b), Is.EqualTo(new[] { chirada, suparna }.OrderBy(b => b)));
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

    [Test]
    public void GarudaKeepsTheChargesFrictionLeftHer()
    {
        int? charges = null;
        var run = ScenarioRun.Execute(typeof(UwuMidrudaScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(1f))
                    charges = p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Garuda)
                        .FindStatus(StatusId.AetheriallyCharged)?.Stacks;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(charges, Is.EqualTo(UwuFrictionState.ChargesAfterFriction));
    }
}
