using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.UwuNative.Friction;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

public class UwuFrictionTests
{
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void BotsClearEitherMistralSongHealer(PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((UwuFrictionStateOverrides)o).MistralSongHealer = healer,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheOffTankTakesTwoCyclonesAndCleansesThemInTheShield()
    {
        int? beforeShield = null, afterShield = null;
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(UwuFrictionScenario.GigastormAt)) beforeShield = Stacks(p);
                if (p.Crossed(UwuFrictionScenario.ShieldAt + 2f)) afterShield = Stacks(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That((beforeShield, afterShield), Is.EqualTo(((int?)2, (int?)0)));

        static int Stacks(ScenarioProbe p) => p.Member(OffTank)!.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
    }

    [Test]
    public void AnOffTankLeftWhereMistralSongHitDiesToTheTornado()
        => Negative<UwuFrictionScenario>(OffTank)
            .FreezeAt(UwuFrictionScenario.MistralSongAt + 0.5f)
            .ShouldKill(ActionId.GreatWhirlwind, OffTank);

    [Test]
    public void TheMainTankDragsGarudaWestOutOfTheMiddle()
    {
        System.Numerics.Vector3? garuda = null;
        var run = ScenarioRun.Execute(typeof(UwuFrictionScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(17f)) garuda = Garuda(p).Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(System.Numerics.Vector2.Distance(new(garuda!.Value.X, garuda.Value.Z), new(-6.5f, 0f)), Is.LessThan(1f), garuda.ToString());
    }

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
                if (!p.Crossed(UwuFrictionScenario.SecondFeatherRainAt)) return;
                foreach (var role in PerRole.All) stacks[role] = p.Member(role)!.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(stacks, Is.EquivalentTo(UwuFrictionState.ThermalLowAfterFriction));
    }

    [Test]
    public void AnOffTankWhoSkipsTheFirstCleanseWipesThePartyWithFourStacks()
        => Negative<UwuFrictionScenario>(OffTank)
            .TeleportAt(UwuFrictionScenario.GigastormAt - 0.1f, to: new(-1.5f, 2.5f))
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
                if (p.Crossed(UwuFrictionScenario.SecondFeatherRainAt)) charges = Garuda(p).FindStatus(StatusId.AetheriallyCharged)?.Stacks;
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
                if (p.Crossed(UwuFrictionScenario.SecondFeatherRainAt + 3f)) p.Member(RegenHealer)!.RemoveStatus(StatusId.ThermalLow);
            },
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Is.EqualTo(new[] { (RegenHealer, "Ended Friction with 0 Thermal Low, not 1") }), run.ToString);
    }

    private static SimEnemy Garuda(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Garuda);
}
