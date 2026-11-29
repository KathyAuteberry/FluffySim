using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.InfernalNails;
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
    public void EveryNailTakesTwoEruptionsAndIfritWakes(int rotation, PartyRole healer)
    {
        var woken = false;
        var run = ScenarioRun.Execute(typeof(UwuInfernalNailsScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuInfernalNailsStateOverrides)o;
                overrides.NailRotation = rotation;
                overrides.SearingWindHealer = healer;
            },
            Probe = p =>
            {
                if (p.Crossed(65f)) woken = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEnemy>().Any(e => e.HasStatus(StatusId.Woken));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(woken, Is.True, run.ToString);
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
}
