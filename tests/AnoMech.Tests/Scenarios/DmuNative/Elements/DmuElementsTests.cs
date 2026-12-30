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
                if (p.Crossed(69f) || p.Crossed(73.9f) || p.Crossed(76f) || p.Crossed(80f))
                    apart.Add(Vector3.Distance(Boss(p, DmuConstants.BNpcBaseId.ChaosP3).Position, Boss(p, DmuConstants.BNpcBaseId.Exdeath).Position));
                if (p.Crossed(77.9f)) toStack = Vector3.Distance(p.Member(MainTank)!.Position, p.Member(OffTank)!.Position);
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
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, 1, new()
        {
            Overrides = o => Layout(o, fireCorner, windClockwiseOfFire, latitudinal, mainTankOnChaos),
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Time is < 69f or > 78f) return;
                var state = ((DmuElementsScenario)p.Game.ActiveScenario!).LastState!;
                var chaos = Boss(p, DmuConstants.BNpcBaseId.ChaosP3).Position;
                var tank = p.Member(state.ExdeathTank)!.Position;
                path.Add((p.Time, float.Atan2(tank.Z - chaos.Z, tank.X - chaos.X) * 180f / float.Pi,
                    Vector3.Distance(tank, p.Member(RegenHealer)!.Position)));
            },
        });

        var turns = path.Zip(path.Skip(1), (a, b) => float.Ieee754Remainder(b.Angle - a.Angle, 360f)).ToList();
        var onTheStack = path.Last(s => s.FromStack > 2f).Time;
        TestContext.Out.WriteLine($"turned {turns.Sum():F0} degrees, least {turns.Min():F2}, on the stack at {onTheStack:F2}");
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(turns.Where(t => t < 0f).Sum(), Is.GreaterThan(-10f), "never counter-clockwise beyond the jitter of a standing bot");
            Assert.That(turns.Sum(), Is.InRange(150f, 210f));
            Assert.That(onTheStack, latitudinal ? Is.InRange(74.1f, 76.5f) : Is.LessThan(72.5f));
        });
    }

    // Along the line from the empty corner to the wind crystal, wind positive.
    [Test, Combinatorial]
    public void ExdeathTankPullsToTheEdgeAndTakesTheBustersOnTheInnerSide([Values(1, 2, 3)] int seed, [Values] bool mainTankOnChaos)
    {
        var tank = new Dictionary<float, float>();
        var exdeath = new Dictionary<float, float>();
        var chaosAt = new Dictionary<float, float>();
        float[] moments = [41.5f, 44.2f, 48f, 51f, 56f, 60.3f, 63.3f, 68.2f];
        var run = ScenarioRun.Execute(typeof(DmuElementsScenario), 0, seed, new()
        {
            Overrides = o => ((DmuElementsStateOverrides)o).MainTankOnChaos = mainTankOnChaos,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                foreach (var at in moments.Where(p.Crossed))
                {
                    var state = ((DmuElementsScenario)p.Game.ActiveScenario!).LastState!;
                    var wind = DmuElementsCorners.Direction(state.WindCorner);
                    float Along(SimCharacter who) => Vector2.Dot(new Vector2(who.Position.X, who.Position.Z), wind);
                    tank[at] = Along(p.Member(state.ExdeathTank)!);
                    exdeath[at] = Along(Boss(p, DmuConstants.BNpcBaseId.Exdeath));
                    chaosAt[at] = Along(Boss(p, DmuConstants.BNpcBaseId.ChaosP3));
                }
            },
        });

        foreach (var at in moments) TestContext.Out.WriteLine($"{at}: tank {tank[at]:F1}, Exdeath {exdeath[at]:F1}, Chaos {chaosAt[at]:F1}");
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(tank[41.5f], Is.EqualTo(-18.5f).Within(0.5f));
            Assert.That(tank[44.2f], Is.EqualTo(-8.2f).Within(0.5f));
            Assert.That(tank[48f], Is.EqualTo(6f).Within(0.5f));
            foreach (var at in new[] { 56f, 60.3f, 63.3f }) Assert.That(tank[at], Is.EqualTo(-8.2f).Within(0.5f));
            foreach (var at in new[] { 44.2f, 51f, 56f, 63.3f }) Assert.That(exdeath[at], Is.EqualTo(-12.4f).Within(1f));
            Assert.That(tank[68.2f], Is.EqualTo(18f).Within(0.6f));
        });
    }

    private static SimEnemy Boss(ScenarioProbe p, uint id) => p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == id);

    private static void Layout(object overrides, int fireCorner, bool windClockwiseOfFire, bool latitudinal, bool mainTankOnChaos)
    {
        var o = (DmuElementsStateOverrides)overrides;
        o.FireCorner = fireCorner;
        o.WindClockwiseOfFire = windClockwiseOfFire;
        o.Latitudinal = latitudinal;
        o.MainTankOnChaos = mainTankOnChaos;
    }
}
