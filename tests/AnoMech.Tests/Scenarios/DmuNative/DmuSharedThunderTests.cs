using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.DmuNative.BlackHole;
using AnoMech.Scenarios.DmuNative.LimitCut;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3BlackHole;

namespace AnoMech.Tests;

// A tank who presses what Learn Mode asks for, and only that, against the damage checks.
public class DmuSharedThunderTests
{
    private const uint Reprisal = 7535;
    private static readonly byte[] TankJobs = [19, 21, 32, 37];
    private static readonly float[] LimitCutHits = [38.57f, 41.6f, 55.75f, 58.78f];
    private static readonly float[] BlackHoleHits = [42.63f, 45.63f, 83.94f, 86.94f];

    private enum Press { Never, WhenAsked, AtTheLastMoment, WhenAskedWithoutReprisal }

    private static ScenarioRun Run(Type scenario, float[] hits, byte job, PartyRole seat, Press press, Action<object> overrides, List<(uint Action, float At, bool Landed)>? pressed = null, int seed = 5)
    {
        var done = new HashSet<object>();
        return ScenarioRun.Execute(scenario, 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            UserActionsEnabled = true,
            StopAt = hits[^1] + 1.5f,
            Overrides = overrides,
            BeforeStart = (_, fake) => fake.BattleCharas.Player.ClassJob = job,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                // The checks skip a player the AI drives, so the hits land on one it lets go of.
                DebugBotControl.Enabled = !hits.Any(h => MathF.Abs(p.Time - h) < 0.1f);
                if (press == Press.Never || p.World.Guidance is not { } guidance || p.World.Party.Player is not { } player) return;
                foreach (var step in guidance.OpenActions.ToList())
                {
                    if (done.Contains(step) || press == Press.AtTheLastMoment && step.Deadline - p.Time > 0.05f) continue;
                    done.Add(step);
                    if (step.ActionId == Reprisal && press == Press.WhenAskedWithoutReprisal) continue;
                    guidance.ActionUsed(step.ActionId);
                    JobActions.ApplyEffects(player, step.ActionId, (ulong)player.GameObjectId, new Random(1));
                    PracticeDefensiveActions.Apply(player, step.ActionId);
                    pressed?.Add((step.ActionId, p.Time, step.ActionId != Reprisal || Exdeath(p) is { } boss && boss.HasStatus(Mitigation.ReprisalStatus)));
                }
            },
        });
    }

    private static SimEnemy? Exdeath(ScenarioProbe p)
        => p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.SpawnConfig is { NameId: UmadConstants.BNpcNameId.Exdeath, Targetable: true });

    private static ScenarioRun LimitCut(byte job, PartyRole seat, ThunderIIIAssignment plan, bool mainTankOnChaos, Press press, List<(uint, float, bool)>? pressed = null, int seed = 5)
        => Run(typeof(DmuLimitCutScenario), LimitCutHits, job, seat, press, o =>
        {
            var overrides = (DmuLimitCutStateOverrides)o;
            overrides.ThunderPlan = plan;
            overrides.MainTankOnChaos = mainTankOnChaos;
        }, pressed, seed);

    private static ScenarioRun BlackHole(byte job, PartyRole seat, ThunderIIIAssignment set1, ThunderIIIAssignment set2, bool mainTankOnChaos, Press press, int seed = 5)
        => Run(typeof(DmuBlackHoleScenario), BlackHoleHits, job, seat, press, o =>
        {
            var overrides = (DmuBlackHoleStateOverrides)o;
            overrides.ThunderSet1 = set1;
            overrides.ThunderSet2 = set2;
            overrides.MainTankOnChaos = mainTankOnChaos;
        }, seed: seed);

    private static bool IsShare(ThunderIIIAssignment plan) => plan is ThunderIIIAssignment.ShareMtFirst or ThunderIIIAssignment.ShareOtFirst;

    private static IEnumerable<TestCaseData> LimitCutTanks()
        => from job in TankJobs
           from seat in new[] { PartyRole.MainTank, PartyRole.OffTank }
           from plan in Enum.GetValues<ThunderIIIAssignment>()
           from chaos in new[] { false, true }
           select new TestCaseData(job, seat, plan, chaos);

    // The plans the settings panel offers together: not two shared sets, nor two invulns from one tank.
    private static IEnumerable<TestCaseData> BlackHoleTanks()
        => from job in TankJobs
           from seat in new[] { PartyRole.MainTank, PartyRole.OffTank }
           from set1 in Enum.GetValues<ThunderIIIAssignment>()
           from set2 in Enum.GetValues<ThunderIIIAssignment>()
           where set1 != set2 && !(IsShare(set1) && IsShare(set2))
           select new TestCaseData(job, seat, set1, set2);

    [TestCaseSource(nameof(LimitCutTanks))]
    public void DoingWhatIsAskedSurvivesLimitCut(byte job, PartyRole seat, ThunderIIIAssignment plan, bool mainTankOnChaos)
    {
        foreach (var press in new[] { Press.WhenAsked, Press.AtTheLastMoment, Press.WhenAskedWithoutReprisal })
        {
            var run = LimitCut(job, seat, plan, mainTankOnChaos, press);
            Assert.That(run.Passed, $"{press}: {run}");
        }
    }

    [TestCaseSource(nameof(LimitCutTanks))]
    public void DoingNothingDiesInLimitCut(byte job, PartyRole seat, ThunderIIIAssignment plan, bool mainTankOnChaos)
        => AssertDiesToThunder(LimitCut(job, seat, plan, mainTankOnChaos, Press.Never), seat);

    [TestCaseSource(nameof(BlackHoleTanks))]
    public void DoingWhatIsAskedSurvivesBlackHole(byte job, PartyRole seat, ThunderIIIAssignment set1, ThunderIIIAssignment set2)
    {
        foreach (var press in new[] { Press.WhenAsked, Press.AtTheLastMoment })
        {
            var run = BlackHole(job, seat, set1, set2, seat == PartyRole.OffTank, press);
            Assert.That(run.Passed, $"{press}: {run}");
        }
    }

    [TestCaseSource(nameof(BlackHoleTanks))]
    public void DoingNothingDiesInBlackHole(byte job, PartyRole seat, ThunderIIIAssignment set1, ThunderIIIAssignment set2)
        => AssertDiesToThunder(BlackHole(job, seat, set1, set2, seat == PartyRole.OffTank, Press.Never), seat);

    // Where the tanks stand for the swap depends on the roll, and the hit splashes 5 y.
    [Test]
    public void TheTankWhoSwapsOutIsClearOfTheSecondHit([Range(1, 12)] int seed, [Values] bool mainTankOnChaos,
        [Values(PartyRole.MainTank, PartyRole.OffTank)] PartyRole seat)
    {
        var shared = seat == PartyRole.MainTank ? ThunderIIIAssignment.ShareMtFirst : ThunderIIIAssignment.ShareOtFirst;
        var invulned = seat == PartyRole.MainTank ? ThunderIIIAssignment.OtInvulnsBoth : ThunderIIIAssignment.MtInvulnsBoth;
        var limitCut = LimitCut(19, seat, shared, mainTankOnChaos, Press.WhenAsked, seed: seed);
        Assert.That(limitCut.Passed, limitCut.ToString);
        var blackHole = BlackHole(19, seat, invulned, shared, mainTankOnChaos, Press.WhenAsked, seed);
        Assert.That(blackHole.Passed, blackHole.ToString);
    }

    private static void AssertDiesToThunder(ScenarioRun run, PartyRole seat)
        => Assert.That(run.Deaths.Any(d => d.Role == seat && d.ActionId == UmadConstants.ActionId.ThunderIII_Resolve), run.ToString);

    [Test]
    public void TheReprisalLimitCutAsksForReachesExdeath([Values] bool mainTankOnChaos,
        [Values(PartyRole.MainTank, PartyRole.OffTank)] PartyRole seat,
        [Values(ThunderIIIAssignment.ShareMtFirst, ThunderIIIAssignment.ShareOtFirst)] ThunderIIIAssignment plan)
    {
        foreach (var press in new[] { Press.WhenAsked, Press.AtTheLastMoment })
        {
            var pressed = new List<(uint Action, float At, bool Landed)>();
            LimitCut(19, seat, plan, mainTankOnChaos, press, pressed);
            var reprisal = pressed.Single(a => a.Action == Reprisal);
            Assert.That(reprisal.Landed, $"{press} at {reprisal.At:F2}");
        }
    }
}
