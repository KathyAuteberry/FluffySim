using System.Collections.Generic;
using static AnoMech.Tests.NegativeRun;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.Elements;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class DmuElementsTests
{
    private const float AfterHeroes = 13f;
    private const float BeforeFirstShot = 51.5f;
    private const float AfterFirstCyclone = 54.2f;
    private const float End = 85f;

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void YanSplitsTheHeroesByRole(int seed)
    {
        PartyRole[] epic = [];
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, seed, new()
        {
            Probe = p =>
            {
                if (!p.Crossed(AfterHeroes)) return;
                epic = PerRole.All.Where(r => p.Member(r)!.HasStatus(DmuConstants.StatusId.EpicHero)).ToArray();
            },
            WriteArtifactsOnFailure = false,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(epic, Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB }));
    }

    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(4, true)]
    [TestCase(5, true)]
    [TestCase(6, true)]
    public void Tlb3KeepsEveryWindForVacuumWave(int seed, bool mainTankOnChaos)
    {
        var windsAtEnd = 0;
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, seed, new()
        {
            Overrides = o => ((DmuElementsStateOverrides)o).MainTankOnChaos = mainTankOnChaos,
            Probe = p =>
            {
                if (!p.Crossed(End)) return;
                windsAtEnd = PerRole.All.Count(r => DmuElementsActions.HasWind(p.Member(r)!));
            },
            WriteArtifactsOnFailure = false,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(windsAtEnd, Is.EqualTo(8));
    }

    [Test]
    public void AWindCaughtByATsunamiClearsAndCallsACyclone()
    {
        var stillWindy = true;
        var cycloned = false;
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, 3, new()
        {
            Overrides = o => ((DmuElementsStateOverrides)o).FireFirst = false,
            Probe = p =>
            {
                if (p.Crossed(BeforeFirstShot)) DragBesideTheCrystalTarget(p, 3f);
                if (!p.Crossed(AfterFirstCyclone)) return;
                stillWindy = DmuElementsActions.HasWind(p.Member(MeleeDpsA)!);
                cycloned = PerRole.All.Any(r => p.Member(r)!.HasStatus(DmuConstants.StatusId.WindResistanceDownII));
            },
            WriteArtifactsOnFailure = false,
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(stillWindy, Is.False, "the Tsunami should have cleared the wind");
        Assert.That(cycloned || run.Deaths.Any(d => d.ActionId == DmuConstants.ActionId.Cyclone), Is.True, "a cleared wind should call a Cyclone");
    }

    [Test]
    public void TwoOverlappingInfernosKill()
    {
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, 3, new()
        {
            Overrides = o => ((DmuElementsStateOverrides)o).FireFirst = true,
            Probe = p =>
            {
                if (p.Crossed(BeforeFirstShot)) DragBesideTheCrystalTarget(p, 6f);
            },
            WriteArtifactsOnFailure = false,
        });

        Assert.That(run.Deaths.Any(d => d.Role == MeleeDpsA && d.ActionId == DmuConstants.ActionId.Inferno), run.ToString);
    }

    private static void DragBesideTheCrystalTarget(ScenarioProbe p, float distance)
    {
        var state = ((DmuElementsScenario)p.Game.ActiveScenario!).LastState!;
        var crystal = DmuElementsCorners.Crystal(state.Corner(state.First));
        var target = PerRole.All.Select(r => p.Member(r)!)
            .OrderBy(m => Vector2.DistanceSquared(new(m.Position.X, m.Position.Z), crystal)).First();
        var at = new Vector2(target.Position.X, target.Position.Z);
        var spot = at + Vector2.Normalize(at - crystal) * distance;
        p.Member(MeleeDpsA)!.SetPosition(new Vector3(spot.X, 0f, spot.Y));
    }

    [Test]
    public void ExdeathTankWithoutAnInvulnDiesToTheBuster()
        => Negative<DmuElementsScenario>(MainTank)
            .WithMitigationChecks()
            .FreezeAt(59f)
            .ShouldKill(DmuConstants.ActionId.ThunderIIIBuster, MainTank);

    [TestCase(1)]
    [TestCase(2)]
    public void BossesWaitMidUntilTheCrystalsAreReadable(int seed)
    {
        var mid = new List<float>();
        var dragged = new List<float>();
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, seed, new()
        {
            StopAt = 40f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                var bosses = p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>()
                    .Where(e => e.IsActive && e.BNpcBaseId is DmuConstants.BNpcBaseId.ChaosP3 or DmuConstants.BNpcBaseId.Exdeath).ToList();
                if (p.Crossed(34.0f)) mid.AddRange(bosses.Select(b => new Vector2(b.Position.X, b.Position.Z).Length()));
                if (p.Crossed(39.5f)) dragged.AddRange(bosses.Select(b => new Vector2(b.Position.X, b.Position.Z).Length()));
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(mid, Has.Count.EqualTo(2).And.All.LessThan(3f));
            Assert.That(dragged, Has.Count.EqualTo(2).And.All.GreaterThan(7f));
        });
    }

    [Test, Combinatorial]
    public void ExdeathIsPulledUnderChaosForTheImplosion([Values(1, 2, 3, 4, 5, 6)] int seed, [Values] bool mainTankOnChaos)
    {
        var apart = new List<float>();
        var toStack = float.NaN;
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, seed, new()
        {
            Overrides = o => ((DmuElementsStateOverrides)o).MainTankOnChaos = mainTankOnChaos,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                SimEnemy Boss(uint id) => p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == id);
                if (p.Crossed(69f) || p.Crossed(73.9f) || p.Crossed(76f) || p.Crossed(80f))
                    apart.Add(Vector3.Distance(Boss(DmuConstants.BNpcBaseId.ChaosP3).Position, Boss(DmuConstants.BNpcBaseId.Exdeath).Position));
                if (p.Crossed(73.4f)) toStack = Vector3.Distance(p.Member(MainTank)!.Position, p.Member(OffTank)!.Position);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(apart, Has.Count.EqualTo(4).And.All.LessThan(2.5f));
        Assert.That(toStack, Is.LessThan(2f));
    }

    [Test, Combinatorial]
    public void ExdeathTankRejoinsTheStackClockwiseAroundChaos([Values(0, 1, 2, 3)] int fireCorner, [Values] bool windClockwiseOfFire,
        [Values] bool latitudinal, [Values] bool mainTankOnChaos)
    {
        var path = new List<(float Time, float Angle, float FromStack)>();
        var bossesApart = 0f;
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, 1, new()
        {
            Overrides = o =>
            {
                var overrides = (DmuElementsStateOverrides)o;
                overrides.FireCorner = fireCorner;
                overrides.WindClockwiseOfFire = windClockwiseOfFire;
                overrides.Latitudinal = latitudinal;
                overrides.MainTankOnChaos = mainTankOnChaos;
            },
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Time is < 69f or > 73.9f) return;
                SimEnemy Boss(uint id) => p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == id);
                var state = ((DmuElementsScenario)p.Game.ActiveScenario!).LastState!;
                var chaos = Boss(DmuConstants.BNpcBaseId.ChaosP3).Position;
                var tank = p.Member(state.ExdeathTank)!.Position;
                path.Add((p.Time, float.Atan2(tank.Z - chaos.Z, tank.X - chaos.X) * 180f / float.Pi,
                    Vector3.Distance(tank, p.Member(RegenHealer)!.Position)));
                bossesApart = float.Max(bossesApart, Vector3.Distance(chaos, Boss(DmuConstants.BNpcBaseId.Exdeath).Position));
            },
        });

        var turns = path.Zip(path.Skip(1), (a, b) => float.Ieee754Remainder(b.Angle - a.Angle, 360f)).ToList();
        var onTheStack = path.Last(s => s.FromStack > 2f).Time;
        TestContext.Out.WriteLine($"turned {turns.Sum():F0} degrees, on the stack at {onTheStack:F2}, bosses at most {bossesApart:F2} apart");
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(turns.Min(), Is.GreaterThan(-0.5f), "never counter-clockwise");
            Assert.That(turns.Sum(), Is.InRange(100f, 260f));
            Assert.That(onTheStack, Is.LessThan(73.5f));
            Assert.That(bossesApart, Is.LessThan(2.5f));
        });
    }
}
