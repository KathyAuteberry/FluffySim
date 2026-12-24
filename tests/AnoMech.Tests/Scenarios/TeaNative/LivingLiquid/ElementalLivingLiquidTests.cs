using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TeaNative.LivingLiquid;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Core.Game.Planar;
using static AnoMech.Scenarios.TeaNative.TeaConstants;

namespace AnoMech.Tests;

// The strat that feeds the dolls plays past 65s: Living Liquid's Proteans at 65.79 and 102.99, Drainage at 85.65,
// the second tornadoes at 92.10, Throttle at 95.38 for 10s and Parting at 123.12.
public class ElementalLivingLiquidTests
{
    private const int Elemental = 1;

    private static ScenarioRun Run(PartyRole player, float? stopAt = null, Action<TeaLivingLiquidStateOverrides>? overrides = null,
        Action<ScenarioProbe>? probe = null, TeaLivingLiquidScenario? scenario = null, bool deathExpected = false, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaLivingLiquidScenario), Elemental, Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = scenario is null ? null : () => scenario,
            PlayerRole = player,
            StopAt = stopAt,
            Overrides = o => overrides?.Invoke((TeaLivingLiquidStateOverrides)o),
            Probe = probe,
            Takeovers = takeovers,
            WriteArtifactsOnFailure = !deathExpected,
        });

    [Test]
    public void ElementalFeedsEveryDollLowAndPlaysToTheEnd([Values(0, 45, 90, 135, 180, 225, 270, 315)] int openSide, [Values(0.1f, 0.9f)] float pace)
    {
        var dollsLeft = -1;
        var run = Run(MainTank, overrides: o =>
        {
            o.FirstTornadoesOpenSide = openSide;
            o.SecondTornadoesOpenSide = (openSide + 135) % 360;
            o.DollRoll = new DollRoll(pace, 0.5f, 0.5f, 0.5f);
        }, probe: p =>
        {
            if (p.Crossed(59.8f)) dollsLeft = p.World.Children.OfType<SimEnemy>().Count(e => e is { IsActive: true, Targetable: true } && e.BNpcBaseId == BNpcBaseId.JagdDoll);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(dollsLeft, Is.Zero);
            Assert.That(run.Elapsed, Is.GreaterThan(135f));
        });
    }

    [Test]
    public void BossesSplitAtBothTellsAndStackForBothPartings()
    {
        var scenario = new TeaLivingLiquidScenario();
        var gaps = new List<float>();
        var run = Run(MainTank, scenario: scenario, probe: p =>
        {
            foreach (var at in (float[])[29.3f, 34.4f, 118f, 123.1f])
                if (p.Crossed(at))
                    gaps.Add(Vector2.Distance(Flat(scenario.LastState!.Objects.LivingLiquid!.Position), Flat(scenario.LastState.Objects.LiquidHand!.Position)));
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(gaps, Has.Count.EqualTo(4));
        Assert.Multiple(() =>
        {
            Assert.That(gaps[0], Is.GreaterThan(15.5f));
            Assert.That(gaps[1], Is.LessThan(7.1f));
            Assert.That(gaps[2], Is.GreaterThan(15.5f));
            Assert.That(gaps[3], Is.LessThan(7.1f));
        });
    }

    [Test]
    public void HealersCleanseFromBothEndsOfThePartyList()
    {
        var cleansed = new Dictionary<PartyRole, float>();
        var run = Run(MainTank, 106f, o => o.Throttled = [MainTank, OffTank, RegenHealer, MeleeDpsB, PhysRangedDps, CasterDps], p =>
        {
            if (p.Time < 95.5f) return;
            foreach (var role in PerRole.All)
                if (!cleansed.ContainsKey(role) && p.Member(role)!.FindStatus(StatusId.Throttle) == null) cleansed[role] = p.Time;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(cleansed.OrderBy(c => c.Value).Select(c => c.Key).Where(r => r is not (ShieldHealer or MeleeDpsA)),
            Is.EqualTo(new[] { MainTank, CasterDps, OffTank, PhysRangedDps, RegenHealer, MeleeDpsB }));
    }

    [Test]
    public void ThrottleRunningOutKills()
    {
        var run = Run(PhysRangedDps, 110f, probe: p =>
        {
            if (p.Crossed(104f)) p.Member(PhysRangedDps)!.AddStatus(StatusId.Throttle, 3f);
        }, deathExpected: true);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths[0].Role, Is.EqualTo(PhysRangedDps));
            Assert.That(run.Deaths[0].ActionId, Is.EqualTo(ActionId.LiquidGaol));
            Assert.That(run.Deaths[0].Time, Is.EqualTo(107f).Within(0.05f));
        });
    }

    [Test]
    public void DpsBesideATankDiesToItsDrainage()
    {
        var run = Run(MeleeDpsA, 88f, probe: p =>
        {
            if (p.Crossed(85f)) p.Member(MeleeDpsA)!.SetPosition(new Placement(p.Member(MainTank)!.Position + new Vector3(0.5f, 0f, 0f), 0f));
        }, deathExpected: true, takeovers: new Takeover(84.9f, null));
        Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Does.Contain((MeleeDpsA, ActionId.Drainage)), run.ToString);
    }

    // On the line-up spot, aimed at by the cast cones and never leaving them.
    [Test]
    public void StayingInLivingLiquidsProteanDies([Values(65f, 102.5f)] float from)
    {
        var run = Run(RegenHealer, from + 6f, deathExpected: true, takeovers: new Takeover(from, null));
        Assert.That(run.Deaths.Select(d => d.Role), Does.Contain(RegenHealer), run.ToString);
        Assert.That(run.Deaths.First(d => d.Role == RegenHealer).ActionId, Is.EqualTo(ActionId.ProteanWaveHelperVisible));
    }
}
