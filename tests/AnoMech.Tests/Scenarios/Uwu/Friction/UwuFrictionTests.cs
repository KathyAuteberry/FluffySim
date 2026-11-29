using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.Friction;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuFrictionTests
{
    // After both Frictions and the melee's cleanses Garuda is one stack short of waking: the off
    // tank keeps two stacks for the Mesohigh, everyone else but the melee keeps one.
    [Test]
    public void BotsLeaveTheThermalLowsWakingGarudaNeeds()
    {
        var stacks = new Dictionary<PartyRole, int>();
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (!p.Crossed(UwuFrictionScenario.FeatherRainAt)) return;
                foreach (var role in PerRole.All) stacks[role] = p.Member(role)!.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(stacks, Is.EquivalentTo(new Dictionary<PartyRole, int>
        {
            [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 1, [ShieldHealer] = 1,
            [MeleeDpsA] = 0, [MeleeDpsB] = 0, [PhysRangedDps] = 1, [CasterDps] = 1,
        }));
    }

    [Test]
    public void AnOffTankWhoSkipsTheFirstCleanseWipesThePartyWithFourStacks()
        => Negative<UwuFrictionScenario>(OffTank)
            .TeleportAt(0.5f, to: new(-1.5f, 2.5f))
            .TeleportAt(UwuFrictionScenario.FrictionAt[1] + 3f, to: new(-5f, 0f))
            .ShouldKillSomeone(ActionId.SuperCyclone3);

    [Test]
    public void BotsLeaveGarudaOneChargeShortOfWaking()
    {
        int? charges = null;
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(UwuFrictionScenario.FeatherRainAt))
                    charges = p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Garuda)
                        .FindStatus(StatusId.AetheriallyCharged)?.Stacks;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(charges, Is.EqualTo(UwuFrictionState.ChargesAfterFriction));
    }

    [Test]
    public void AHealerWhoCleansesTheirStackDiesAtTheEndOfFriction()
    {
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            PlayerRole = RegenHealer,
            Probe = p =>
            {
                if (p.Crossed(UwuFrictionScenario.FeatherRainAt + 3f)) p.Member(RegenHealer)!.RemoveStatus(StatusId.ThermalLow);
            },
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Is.EqualTo(new[] { (RegenHealer, "Ended Friction with 0 Thermal Low, not 1") }), run.ToString);
    }
}
