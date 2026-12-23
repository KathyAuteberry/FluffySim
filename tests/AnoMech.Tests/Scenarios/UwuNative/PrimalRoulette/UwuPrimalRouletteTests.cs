using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.PrimalRoulette;
using AnoMech.Scenarios.UwuNative.Ultima;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using S = AnoMech.Scenarios.UwuNative.PrimalRoulette.UwuPrimalRouletteScenario;

namespace AnoMech.Tests;

public class UwuPrimalRouletteTests
{
    private static NegativeRun<S> WithFirst(UwuPrimal first, PartyRole role)
        => Negative<S>(role).Overrides<UwuPrimalRouletteStateOverrides>(o => o.FirstPrimal = first);

    [Test]
    public void EveryPrimalOrderIsCleared([Values] UwuPrimal first, [Values(1, 2, 3)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(S), 0, seed, new ScenarioRunOptions
        {
            Overrides = o => ((UwuPrimalRouletteStateOverrides)o).FirstPrimal = first,
        });
        Assert.That(run.Failure, Is.Null, run.ToString());
        Assert.That(run.Deaths, Is.Empty, run.ToString());
    }

    [Test]
    public void UltimaKillsTheWholePartyWithoutTheTankLimitBreak()
        => Negative<S>(MeleeDpsA)
            .At(S.UltimaAt + 1f, p => p.World.Party.LimitBreak.Set(0f))
            .ShouldKill(UwuConstants.ActionId.Ultima, AllBut());

    [Test]
    public void AnOrbTakenAloneKillsADps()
        => Negative<S>(MeleeDpsA)
            .TeleportAt(S.OrbsAt + 0.5f, new Vector2(8f, -8f))
            .FreezeAt(S.OrbsAt + 0.6f)
            .ShouldKill(UwuConstants.ActionId.UltimaplasmBurst, MeleeDpsA);

    [Test]
    public void OrbsNobodyTakesWipeTheParty()
        => Negative<S>(MeleeDpsA)
            .At(S.OrbsAt - 0.3f, p =>
            {
                foreach (var role in AllBut()) p.World.Party.Get(role)!.AddStatus(UwuConstants.StatusId.Fetters);
            })
            .TeleportAt(S.OrbsAt - 0.2f, new Vector2(0f, 0f))
            .ShouldKillSomeone(UwuConstants.ActionId.FusionBurst);

    [TestCase(3, false)]
    [TestCase(4, true)]
    public void ViscousAetheroplasmNeedsFivePlayers(int absent, bool kills)
    {
        var scenario = new S();
        var run = ScenarioRun.Execute(typeof(S), 0, 7391, new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            StopAt = S.ViscousBurstsAt[0] + 1f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UwuPrimalRouletteStateOverrides)o).FirstPrimal = UwuPrimal.Garuda,
            Probe = probe =>
            {
                if (!probe.Crossed(S.ViscousBurstsAt[0] - 0.1f)) return;
                var holder = scenario.LastState!.ViscousTargets[0];
                var away = AllBut(holder).TakeLast(absent).ToArray();
                foreach (var role in AllBut()) probe.World.Party.Get(role)!.SetPosition(new Vector3(0f, 0f, away.Contains(role) ? 6f : -6f));
            },
        });
        var killed = run.Deaths.Any(d => d.ActionId == UwuConstants.ActionId.ViscousAetheroplasmEffect);
        Assert.That(killed, Is.EqualTo(kills), run.ToString());
    }

    [Test]
    public void StayingInsideTheWickedWheelKills()
        => WithFirst(UwuPrimal.Garuda, CasterDps)
            .TeleportAt(S.PrimalsAt[0] + S.WickedWheelAfter + 1f, new Vector2(0f, -5f))
            .ShouldKill(UwuConstants.ActionId.WickedWheelAwaken, CasterDps);

    [Test]
    public void StayingOutsideKillsWithTheWickedTornado()
        => WithFirst(UwuPrimal.Garuda, CasterDps)
            .TeleportAt(S.PrimalsAt[0] + S.WickedTornadoAfter - 0.2f, new Vector2(0f, -10.5f))
            .ShouldKill(UwuConstants.ActionId.WickedTornado, CasterDps);

    [Test]
    public void StandingBetweenTheCornersKillsWithCrimsonCyclone()
        => WithFirst(UwuPrimal.Ifrit, CasterDps)
            .TeleportAt(S.PrimalsAt[0] + S.CrimsonCycloneAfter + 1.5f, new Vector2(-17f, 0f))
            .ShouldKill(UwuConstants.ActionId.CrimsonCyclone, CasterDps);

    [Test]
    public void StayingNorthKillsWithWeightOfTheLand()
        => WithFirst(UwuPrimal.Titan, CasterDps)
            .FreezeAt(S.PrimalsAt[0] + S.WeightsAfter[0])
            .ShouldKill(UwuConstants.ActionId.WeightOfTheLand, CasterDps);

    [Test]
    public void UltimaTakesItsChargingStateBeforeItFalls()
    {
        FakeGame? native = null;
        ScenarioRun.Execute(typeof(S), 0, 7391, new() { ConfigureNative = f => native = f });
        Assert.That(native!.Timeline.Rows.Where(row => row["kind"] == "ac" && row["id"] == "0x3F" && row["p"] == "0x5"), Has.Exactly(1).Items);
    }

    [Test]
    public void TheFullPhaseEndsWithThePrimalRoulette([Values(1, 2, 3, 4)] int seed)
    {
        FakeGame? native = null;
        var run = ScenarioRun.Execute(typeof(UwuUltimaScenario), 0, seed, new() { ConfigureNative = f => native = f });
        Assert.That(run.Failure, Is.Null, run.ToString());
        Assert.That(run.Deaths, Is.Empty, run.ToString());
        Assert.That(native!.Timeline.Rows.Where(row => row["kind"] == "ac" && row["id"] == "0x3F" && row["p"] == "0x5"), Has.Exactly(1).Items);
    }
}
