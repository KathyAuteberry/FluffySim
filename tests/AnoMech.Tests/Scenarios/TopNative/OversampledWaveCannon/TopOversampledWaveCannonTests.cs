using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TopNative.OversampledWaveCannon;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class TopOversampledWaveCannonTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void EveryMonitorHitsTwoPlayersAndEveryPlayerIsHitOnce(bool omegaCleavesEast)
    {
        var stacks = new Dictionary<PartyRole, int>();
        var run = ScenarioRun.Execute(typeof(TopOversampledWaveCannonScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((TopOversampledWaveCannonStateOverrides)o).OmegaCleavesEast = omegaCleavesEast,
            Probe = p =>
            {
                if (!p.Crossed(TopOversampledWaveCannonScenario.WaveCannonCast + TopOversampledWaveCannonScenario.FiresAfterCast + 0.8f)) return;
                foreach (var role in PerRole.All) stacks[role] = p.Member(role)!.FindStatus(StatusId.TwiceComeRuin)?.Stacks ?? 0;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(stacks.Values, Is.All.EqualTo(1), string.Join(", ", stacks.Select(kv => $"{kv.Key}={kv.Value}")));
    }

    private static IEnumerable<TestCaseData> EveryMonitorTrio()
        => from a in PerRole.All from b in PerRole.All from c in PerRole.All
           where a < b && b < c
           select new TestCaseData(a, b, c);

    [TestCaseSource(nameof(EveryMonitorTrio))]
    public void MonitorsGetBindsAndTheOthersAttacksFromNorthToSouth(PartyRole a, PartyRole b, PartyRole c)
    {
        PartyRole[] monitors = [a, b, c];
        PartyRole[] lineUp = [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        IReadOnlyDictionary<Sign, PartyRole>? beforeMonitors = null, marked = null, cleared = null;
        var run = ScenarioRun.Execute(typeof(TopOversampledWaveCannonScenario), 0, 7, new()
        {
            Overrides = o =>
            {
                foreach (var role in monitors) ((TopOversampledWaveCannonStateOverrides)o).Monitor.Set(role, true);
            },
            Probe = p =>
            {
                if (p.Crossed(TopOversampledWaveCannonScenario.MonitorsAt)) beforeMonitors = NativeSigns.Roles(p.World);
                if (p.Crossed(TopOversampledWaveCannonScenario.MonitorsAt + 2.5f)) marked = NativeSigns.Roles(p.World);
                if (p.Crossed(TopOversampledWaveCannonScenario.WaveCannonCast + TopOversampledWaveCannonScenario.FiresAfterCast + 1f)) cleared = NativeSigns.Roles(p.World);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(beforeMonitors, Is.Empty);
        Assert.That(new[] { Sign.Bind1, Sign.Bind2, Sign.Bind3 }.Select(sign => marked![sign]), Is.EqualTo(lineUp.Where(monitors.Contains)));
        Assert.That(new[] { Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Attack5 }.Select(sign => marked![sign]),
            Is.EqualTo(lineUp.Where(role => !monitors.Contains(role))));
        Assert.That(cleared, Is.Empty);
    }

    [Test]
    public void StandingOnTheMiddlePlayerDoublesTheirHit()
        => Negative<TopOversampledWaveCannonScenario>(RegenHealer)
            .Overrides<TopOversampledWaveCannonStateOverrides>(o => { o.Monitor.Mine = false; o.OmegaCleavesEast = false; })
            .TeleportAt(TopOversampledWaveCannonScenario.WaveCannonCast + 6f, to: new Vector2(-3.5f, 0f))
            .ShouldKillSomeone(ActionId.OversampledWaveCannonAoe);
}
