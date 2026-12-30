using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative.LimitCut;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class DmuLimitCutTests
{
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void EitherTankCanHoldChaos(int seed, bool mainTankOnChaos)
    {
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
        {
            Overrides = o => ((DmuLimitCutStateOverrides)o).MainTankOnChaos = mainTankOnChaos,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
    }

    private static System.Collections.Generic.IEnumerable<TestCaseData> PlansAndSplits()
    {
        foreach (var plan in System.Enum.GetValues<ThunderIIIAssignment>())
            foreach (var mainTankOnChaos in new[] { false, true })
                foreach (var seed in new[] { 3, 4 })
                    yield return new TestCaseData(plan, mainTankOnChaos, seed);
    }

    [TestCaseSource(nameof(PlansAndSplits))]
    public void BothThunderSetsAreSurvivedUnderEveryPlan(ThunderIIIAssignment plan, bool mainTankOnChaos, int seed)
    {
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
        {
            Overrides = o =>
            {
                var overrides = (DmuLimitCutStateOverrides)o;
                overrides.ThunderPlan = plan;
                overrides.MainTankOnChaos = mainTankOnChaos;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(58.78f));
    }

    [Test]
    public void CyclonesWithoutATankLimitBreakKillTheStack()
        => Negative<DmuLimitCutScenario>(CasterDps)
            .At(14.0f, p => p.World.Party.LimitBreak.Set(0f))
            .ShouldKill(UmadConstants.ActionId.Cyclone, PerRole.All);

    [Test, Combinatorial]
    public void ATankWhoNeverMovesFromTheOpeningKeepsExdeathInPlace([Values(MainTank, OffTank)] PartyRole seat, [Values(1, 3, 5, 7)] int bossSpot)
    {
        System.Numerics.Vector3? spawned = null;
        var walked = float.NaN;
        ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, 1, new()
        {
            PlayerRole = seat, StopAt = 7.5f, Takeovers = [new Takeover(0f, null)], WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                ((DmuLimitCutStateOverrides)o).BossSpot = bossSpot;
                ((DmuLimitCutStateOverrides)o).MainTankOnChaos = seat == OffTank;
            },
            Probe = p =>
            {
                var exdeath = ((DmuLimitCutScenario)p.Game.ActiveScenario!).LastState!.Objects.Exdeath!.Position;
                spawned ??= exdeath;
                walked = System.Numerics.Vector3.Distance(spawned.Value, exdeath);
            },
        });
        Assert.That(walked, Is.LessThan(0.1f));
    }

    [Test, Combinatorial]
    public void VacuumWaveSendsEveryoneAcrossTheMiddle([Values(MainTank, OffTank)] PartyRole seat, [Values(1, 3, 5, 7)] int bossSpot, [Values(1, 2, 3)] int seed)
    {
        var exdeath = System.Numerics.Vector3.Zero;
        var before = new System.Collections.Generic.Dictionary<PartyRole, System.Numerics.Vector3>();
        var after = new System.Collections.Generic.Dictionary<PartyRole, System.Numerics.Vector3>();
        var run = ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, seed, new()
        {
            PlayerRole = seat, StopAt = 18.5f, Takeovers = [new Takeover(0f, null)], WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                ((DmuLimitCutStateOverrides)o).BossSpot = bossSpot;
                ((DmuLimitCutStateOverrides)o).MainTankOnChaos = seat == OffTank;
            },
            Probe = p =>
            {
                if (p.Crossed(8.3f)) DebugBotControl.Enabled = true;
                if (p.Crossed(16.1f))
                {
                    exdeath = ((DmuLimitCutScenario)p.Game.ActiveScenario!).LastState!.Objects.Exdeath!.Position;
                    foreach (var role in PerRole.All) before[role] = p.Member(role)!.Position;
                }
                if (!p.Crossed(17.45f)) return;
                foreach (var role in PerRole.All) after[role] = p.Member(role)!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(exdeath.Length(), Is.GreaterThan(10f));
        var inward = -System.Numerics.Vector3.Normalize(exdeath);
        foreach (var role in PerRole.All)
        {
            Assert.That(System.Numerics.Vector3.Dot(before[role], inward), Is.LessThan(0f), $"{role} waits on Exdeath's side");
            Assert.That(System.Numerics.Vector3.Dot(System.Numerics.Vector3.Normalize(after[role] - before[role]), inward), Is.GreaterThan(0.9f), $"{role}");
        }
    }

    private const ushort Rampart = 1191;
    private const ushort DarkMind = 746;
    private const ushort Oblation = 2682;
    private const ushort ShadowedVigil = 3835;

    // Share, MT first: the main tank stands on Exdeath for the first hit at ~38.6s.
    private const float BeforeFirstThunder = 38.0f;
    // The off tank has swapped in for the second hit at ~41.6s.
    private const float BeforeSecondThunder = 41.4f;
    // The bots take the seat back for the next set, 17 s later.
    private const float AfterTheFirstSet = 42.0f;

    private static void Give(ScenarioProbe p, params ushort[] statuses)
    {
        foreach (var status in statuses) p.World.Party.Player!.AddStatus(status, 20f);
    }

    // The second hit of the set on the tank that took the first.
    private static void GiveSecondHitOnTheSameTank(ScenarioProbe p, params ushort[] statuses)
    {
        p.World.Party.Player!.AddStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f);
        Give(p, statuses);
    }

    // The first tank has to be out again before the second hit.
    private const float WhenTheTanksSwap = 38.88f;

    private static ScenarioRun RunThunder(PartyRole role, float freezeAt, Action<ScenarioProbe> setUp, float resumeAt = AfterTheFirstSet)
        => ScenarioRun.Execute(typeof(DmuLimitCutScenario), 0, 1, new()
        {
            PlayerRole = role,
            UserActionsEnabled = true,
            Takeovers = [new Takeover(freezeAt, null)],
            Probe = p =>
            {
                if (p.Crossed(freezeAt)) setUp(p);
                if (p.Crossed(resumeAt)) DebugBotControl.Enabled = true;
            },
            WriteArtifactsOnFailure = false,
        });

    [Test]
    public void TheFirstThunderTakesRampartAndTwoShortMitigations()
    {
        var run = RunThunder(MainTank, BeforeFirstThunder, p => Give(p, Rampart, DarkMind, Oblation), WhenTheTanksSwap);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheFirstThunderKillsOnRampartAndOneShortMitigation()
        => Negative<DmuLimitCutScenario>(MainTank)
            .WithMitigationChecks()
            .FreezeAt(BeforeFirstThunder)
            .At(BeforeFirstThunder, p => Give(p, Rampart, Oblation))
            .Seed(1)
            .ShouldKill(UmadConstants.ActionId.ThunderIII_Resolve, MainTank);

    [Test]
    public void TheSecondThunderOnTheSameTankTakesRampartAndAFortyPercent()
    {
        var run = RunThunder(OffTank, BeforeSecondThunder, p => GiveSecondHitOnTheSameTank(p, Rampart, ShadowedVigil));
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheSecondThunderOnTheSameTankKillsOnShortMitigationsAlone()
        => Negative<DmuLimitCutScenario>(OffTank)
            .WithMitigationChecks()
            .FreezeAt(BeforeSecondThunder)
            .At(BeforeSecondThunder, p => GiveSecondHitOnTheSameTank(p, Rampart, DarkMind, Oblation))
            .Seed(1)
            .ShouldKill(UmadConstants.ActionId.ThunderIII_Resolve, OffTank);
}
