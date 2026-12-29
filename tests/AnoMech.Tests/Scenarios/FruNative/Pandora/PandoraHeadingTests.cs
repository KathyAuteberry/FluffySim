using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.FulgentBlade;
using AnoMech.Scenarios.FruNative.Pandora;
using AnoMech.Scenarios.FruNative.ParadiseRegained;
using Constants = AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

public class PandoraHeadingTests
{
    private static float DegreesOff(SimEnemy boss, Vector3 target)
    {
        var to = target - boss.Position;
        var heading = new Vector3(MathF.Sin(boss.Rotation), 0f, MathF.Cos(boss.Rotation));
        return MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(to with { Y = 0f }), heading), -1f, 1f)) * 180f / MathF.PI;
    }

    [Test, Combinatorial]
    public void InTheFullPhasePandoraOnlyLooksAwayFromHerTankWhileHerCastsHoldHer([Values(0, 1)] int strat, [Values(1, 2, 3, 4)] int seed)
    {
        // The off tank holds her from the second wing to the last tower; the lines keep her heading.
        (float From, float To)[] elsewhere = [(56.7f, 60.6f), (67.6f, 90.3f), (173.8f, 177.7f), (179.4f, 202.1f)];
        var wrong = new List<string>();
        var run = ScenarioRun.Execute(typeof(FruPandoraSequenceScenario), strat, seed, new()
        {
            Probe = p =>
            {
                if (p.Time < 2f || elsewhere.Any(w => p.Time > w.From && p.Time < w.To)) return;
                var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == Constants.BNpcBaseId.Pandora);
                if (boss.AnimationLock || p.Member(PartyRole.MainTank) is not { } tank) return;
                if (tank.Position.Length() > 1f && DegreesOff(boss, tank.Position) is > 25f and var off) wrong.Add($"{p.Time:F2}: {off:F0} degrees off");
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(wrong, Is.Empty);
    }

    [Test, Combinatorial]
    public void TheMainTankHasHerNorthForEachParadiseAndPolarizingCast([Values(0, 1)] int strat, [Values(1, 2, 3, 4, 5, 6)] int seed)
    {
        var casts = 0;
        var run = ScenarioRun.Execute(typeof(FruPandoraSequenceScenario), strat, seed, new()
        {
            Probe = p =>
            {
                if (!new[] { 38.75f, 67.8f, 96.5f, 155.9f, 179.6f, 246.4f }.Any(p.Crossed)) return;
                casts++;
                var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == Constants.BNpcBaseId.Pandora);
                Assert.That(DegreesOff(boss, boss.Position - Vector3.UnitZ), Is.LessThan(12f), $"at {p.Time:F2}");
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(casts, Is.EqualTo(6));
    }

    [TestCase(typeof(FruParadiseRegainedScenario), 26f)]
    [TestCase(typeof(FruPandorasBoxScenario), 18f)]
    [TestCase(typeof(FruFulgentBladeScenario), 25f)]
    public void ShePicksUpHerTankAgainInTheSingleMechanics(Type type, float at)
    {
        var off = 180f;
        var run = ScenarioRun.Execute(type, 0, 2, new()
        {
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == Constants.BNpcBaseId.Pandora);
                off = DegreesOff(boss, p.Member(PartyRole.MainTank)!.Position);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(off, Is.LessThan(25f));
    }
}
