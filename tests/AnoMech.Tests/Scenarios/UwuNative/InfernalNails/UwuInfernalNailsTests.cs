using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative;
using AnoMech.Scenarios.UwuNative.InfernalNails;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuInfernalNailsTests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from rotation in UwuNails.Rotations
        from healer in new[] { RegenHealer, ShieldHealer }
        select new TestCaseData(rotation, healer);

    [TestCaseSource(nameof(Rolls))]
    public void BotsClearEveryNailLayoutThroughBothCyclonesAndIfritWakes(int rotation, PartyRole healer)
    {
        var woken = false;
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuInfernalNailsStateOverrides)o;
                overrides.NailRotation = rotation;
                overrides.SearingWindHealer = healer;
                overrides.CycloneSearingWindHealer = healer == RegenHealer ? ShieldHealer : RegenHealer;
            },
            Probe = p =>
            {
                if (p.Crossed(66f)) woken = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEnemy>().Any(e => e.HasStatus(StatusId.Woken));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(woken, Is.True, run.ToString);
    }

    [Test]
    public void EachNailGrowsTwiceAndChargesIfritAsItBursts()
    {
        int[]? nailStacks = null;
        int? charges = null;
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                var enemies = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEnemy>().ToArray();
                if (p.Crossed(UwuInfernalNailsScenario.NailDiesAt[0] - 0.5f))
                    nailStacks = enemies.Where(e => e.BNpcBaseId == BNpcBaseId.InfernalNail)
                        .Select(e => (int)Math.Min(e.FindStatus(StatusId.DamageUp)?.Stacks ?? 0, e.FindStatus(StatusId.VulnerabilityDown)?.Stacks ?? 0)).ToArray();
                if (p.Crossed(UwuInfernalNailsScenario.NailDiesAt[2] + 1.5f))
                    charges = enemies.First(e => e.BNpcBaseId == BNpcBaseId.Ifrit).FindStatus(StatusId.AetheriallyCharged)?.Stacks;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(nailStacks, Is.EqualTo(new[] { 2, 2, 2, 2 }));
        Assert.That(charges, Is.EqualTo(3));
    }

    [Test]
    public void ASearingWindHealerWhoStaysInTheStackBurnsTheParty()
        => Negative<UwuInfernalNailsScenario>(RegenHealer)
            .Overrides<UwuInfernalNailsStateOverrides>(o => { o.NailRotation = 0; o.SearingWindHealer = RegenHealer; })
            .TeleportAt(UwuInfernalNailsScenario.InfernoHowlAt + 0.5f, to: new(-0.96f, 2.31f))
            .ShouldKillSomeone(ActionId.SearingWind);

    [Test]
    public void APlayerWithoutArmsLengthIsKnockedOffTheArena()
        => Negative<UwuInfernalNailsScenario>(MeleeDpsA)
            .TeleportAt(UwuInfernalNailsScenario.HellfireAt, to: new(0f, -8f))
            .ShouldKill(global::AnoMech.Tests.NegativeRun.TheEnvironment, MeleeDpsA);

    [Test]
    public void APlayerLeftInTheMiddleDiesToTheFirstCyclonesClones()
        => Negative<UwuInfernalNailsScenario>(MeleeDpsA)
            .TeleportAt(UwuInfernalNailsScenario.FirstCycloneAt, to: new(0f, 0f))
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);

    // Nails at 0/45/135/270 destroyed bottom-right first: the blue Ifrit dashes from 135, so its
    // afterburn crosses the centre along 0-180 and 90-270.
    [Test]
    public void APlayerOnTheAfterburnsLineDies()
        => Negative<UwuInfernalNailsScenario>(MeleeDpsA)
            .Overrides<UwuInfernalNailsStateOverrides>(o => o.NailRotation = 0)
            .TeleportAt(UwuInfernalNailsScenario.DashAt[0] + UwuInfernalNailsScenario.DashResolves + 0.3f, to: new(0f, -16f))
            .ShouldKill(ActionId.CrimsonCycloneAwaken, MeleeDpsA);

    [Test]
    public void TheTwoCycloneSearingWindsGoToDifferentHealers()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var state = new UwuInfernalNailsState(new AnoMech.Scenarios.Rng(seed), new());
            Assert.That(state.LastSearingWindHealer, Is.Not.EqualTo(state.CycloneSearingWindHealer));
        }
    }

    [Test]
    public void EachIncinerateLeavesTheOffTankWithFireResistanceDown()
    {
        var debuffed = new List<bool>();
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                foreach (var at in UwuInfernalNailsScenario.IncinerateAt)
                    if (p.Crossed(at + 2.5f)) debuffed.Add(p.Member(OffTank)!.HasStatus(StatusId.FireResistanceDownII));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(debuffed, Is.EqualTo(new[] { true, true, true }));
    }

    [Test]
    public void AMainTankWhoNeverProvokesDies()
    {
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            PlayerRole = MainTank,
            Takeovers = [new Takeover(UwuInfernalNailsScenario.IncinerateAt[2] + 0.3f, TeleportTo: null)],
        });
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Has.Member((MainTank, "Didn't Provoke Ifrit after the third Incinerate")), run.ToString);
    }

    [Test]
    public void AMainTankWhoProvokesAfterTheThirdIncinerateHoldsIfrit()
    {
        float? toMainTank = null, toOffTank = null;
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            PlayerRole = MainTank,
            Probe = p =>
            {
                var ifrit = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEnemy>().First(e => e.BNpcBaseId == BNpcBaseId.Ifrit);
                if (p.Crossed(UwuInfernalNailsScenario.IncinerateAt[2] + 1f)) ifrit.Provoke(p.Member(MainTank)!);
                if (!p.Crossed(UwuInfernalNailsScenario.NailsAt + 1f)) return;
                toMainTank = System.Numerics.Vector3.Distance(ifrit.Position, p.Member(MainTank)!.Position);
                toOffTank = System.Numerics.Vector3.Distance(ifrit.Position, p.Member(OffTank)!.Position);
            },
        });
        Assert.That(run.Deaths.Where(d => d.Role == MainTank), Is.Empty, run.ToString);
        Assert.That(toMainTank, Is.LessThan(toOffTank));
    }
}
