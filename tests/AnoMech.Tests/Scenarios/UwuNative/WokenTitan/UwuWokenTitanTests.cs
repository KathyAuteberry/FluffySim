using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.UwuNative.WokenTitan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class UwuWokenTitanTests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from landing in UwuWokenTitanState.Cardinals
        from jump in UwuWokenTitanState.Cardinals.Where(j => j != landing)
        from healer in new[] { RegenHealer, ShieldHealer }
        select new TestCaseData(landing, jump, healer);

    [TestCaseSource(nameof(Rolls))]
    public void BotsClearEveryLandingJumpAndGaol(int landing, int jump, PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuWokenTitanScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuWokenTitanStateOverrides)o;
                overrides.Landing = landing;
                overrides.Jump = jump;
                overrides.GaolHealer = healer;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TitanNeverJumpsToTheCardinalHeStandsOn()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var state = new UwuWokenTitanState(new AnoMech.Scenarios.Rng(seed), new());
            Assert.That(state.Jump, Is.Not.EqualTo(state.Frame.Cardinal));
        }
    }

    // Titan north at (0,-14) aims at the off tank in front of him; (3.75,-4.7) lies 22° off his line
    // to the centre, between the first lines and on one of the bisecting second set.
    [Test]
    public void APlayerWhoDoesNotStepIntoTheFirstLinesDiesToTheSecond()
        => Negative<UwuWokenTitanScenario>(MeleeDpsA)
            .Overrides<UwuWokenTitanStateOverrides>(o => o.Landing = 0)
            .TeleportAt(UwuWokenTitanScenario.FirstLandslideAt + 2.4f, to: new(3.75f, -4.7f))
            .ShouldKill(ActionId.LandslideAwaken, MeleeDpsA);

    [Test]
    public void APlayerOnTheJumpSideDiesToGeocrush()
        => Negative<UwuWokenTitanScenario>(MeleeDpsA)
            .Overrides<UwuWokenTitanStateOverrides>(o => { o.Landing = 180; o.Jump = 0; })
            .TeleportAt(UwuWokenTitanScenario.JumpAt, to: new(0f, -8f))
            .ShouldKill(ActionId.Geocrush, MeleeDpsA);

    [TestCase(0, 90)]
    [TestCase(90, 270)]
    [TestCase(180, 0)]
    [TestCase(270, 180)]
    public void ThePartyGathersNorthWestBeforeTheJump(int landing, int jump)
    {
        var spread = new List<float>();
        var run = ScenarioRun.Execute(typeof(UwuWokenTitanScenario), 0, 7, new()
        {
            Overrides = o => { var w = (UwuWokenTitanStateOverrides)o; w.Landing = landing; w.Jump = jump; },
            Probe = p =>
            {
                if (!p.Crossed(UwuWokenTitanScenario.JumpAt - 0.1f)) return;
                var northWest = UwuSpawn.Polar(315f, 8f);
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) spread.Add(System.Numerics.Vector3.Distance(member.Position, northWest));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(spread, Has.Count.EqualTo(8));
        Assert.That(spread, Has.All.LessThan(1.5f));
    }

    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void TheGaoledHealerIsJailedOnMarkerOne(PartyRole healer)
    {
        float? fromCentre = null;
        var run = ScenarioRun.Execute(typeof(UwuWokenTitanScenario), 0, 11, new()
        {
            Overrides = o => ((UwuWokenTitanStateOverrides)o).GaolHealer = healer,
            Probe = p =>
            {
                if (p.Crossed(UwuWokenTitanScenario.GaolAt) && p.Member(healer) is { } member)
                    fromCentre = new System.Numerics.Vector2(member.Position.X, member.Position.Z).Length();
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(fromCentre, Is.LessThan(1f));
    }

    [Test]
    public void AFreedHealerWhoStaysOnMarkerOneDiesToTheLandslide()
        => Negative<UwuWokenTitanScenario>(RegenHealer)
            .Overrides<UwuWokenTitanStateOverrides>(o => o.GaolHealer = RegenHealer)
            .TeleportAt(UwuWokenTitanScenario.GaolBrokenAt + 0.1f, to: new(0f, 0f))
            .ShouldKillSomeone(ActionId.LandslideTitan);
}

