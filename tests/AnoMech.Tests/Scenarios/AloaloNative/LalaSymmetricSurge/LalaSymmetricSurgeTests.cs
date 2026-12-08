using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.LalaSymmetricSurge;

namespace AnoMech.Tests;

public class LalaSymmetricSurgeTests
{
    [Test]
    public void TheSlotsNumberTheSquaresRowByRowFromTheNorthWest()
    {
        Assert.That(LalaSymmetricSurgeState.Slot(new Vector2(-16f, -16f)), Is.EqualTo(13));
        Assert.That(LalaSymmetricSurgeState.Slot(new Vector2(8f, 0f)), Is.EqualTo(26));
        Assert.That(LalaSymmetricSurgeState.Slot(new Vector2(16f, 16f)), Is.EqualTo(37));
    }

    [Test]
    public void TheHalfTurnedLayoutMatchesTheSecondRetailRun()
    {
        var state = new LalaSymmetricSurgeState(new Rng(1), new() { HalfTurned = true });
        Assert.That(state.PlotStep(0).Select(LalaSymmetricSurgeState.Slot), Is.EquivalentTo(new byte[] { 16, 17 }));
        Assert.That(state.PlotStep(6).Select(LalaSymmetricSurgeState.Slot), Is.EquivalentTo(new byte[] { 34 }));
        Assert.That(state.Golems.Select(g => g.At.X), Is.All.EqualTo(-22.5f));
    }

    [Test]
    public void TheBotsClearEveryLayout([Values(false, true)] bool halfTurned, [Range(1, 8)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(LalaSymmetricSurgeScenario), 0, seed, new()
        {
            Overrides = o => ((LalaSymmetricSurgeStateOverrides)o).HalfTurned = halfTurned,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StayingOnTheArcanePointSquareDies()
    {
        var run = ScenarioRun.Execute(typeof(LalaSymmetricSurgeScenario), 0, 2, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((LalaSymmetricSurgeStateOverrides)o).HalfTurned = false,
            Takeovers = [new Takeover(25f, new Vector2(-8f, 8f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }

    // Tank with D1 and healer with D2, the DPS swapping when both stacks would land in one pair.
    [TestCase(PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA)]
    [TestCase(PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA)]
    [TestCase(PartyRole.MainTank, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA)]
    [TestCase(PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsA)]
    [TestCase(PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps)]
    [TestCase(PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.PhysRangedDps)]
    public void TheTankStacksWithD1UnlessBothStacksWouldShareAPair(PartyRole first, PartyRole second, PartyRole tanksPartner)
    {
        PartyRole? partner = null;
        var run = ScenarioRun.Execute(typeof(LalaSymmetricSurgeScenario), 0, 1, new()
        {
            Overrides = o => ((LalaSymmetricSurgeStateOverrides)o).SurgeTargets = [first, second],
            Probe = p =>
            {
                if (!p.Crossed(LalaSymmetricSurgeScenario.SurgeResolves - 0.1f)) return;
                var tank = p.Member(PartyRole.MainTank)!.Position;
                partner = new[] { PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps }
                    .OrderBy(r => Vector3.Distance(p.Member(r)!.Position, tank)).First();
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(partner, Is.EqualTo(tanksPartner));
    }
}
