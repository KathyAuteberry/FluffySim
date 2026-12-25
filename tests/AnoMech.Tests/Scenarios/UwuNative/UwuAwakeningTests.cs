using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative;
using AnoMech.Scenarios.UwuNative.Annihilation;
using AnoMech.Scenarios.UwuNative.Friction;
using AnoMech.Scenarios.UwuNative.InfernalNails;
using AnoMech.Scenarios.UwuNative.Predation;
using AnoMech.Scenarios.UwuNative.PrimalRoulette;
using AnoMech.Scenarios.UwuNative.Suppression;
using AnoMech.Scenarios.UwuNative.WakingGaruda;
using AnoMech.Scenarios.UwuNative.WakingTitan;
using AnoMech.Scenarios.UwuNative.WokenTitan;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

public class UwuAwakeningTests
{
    private const int Woken = 4;

    [Test]
    public void GarudaGainsAChargeHalfASecondAfterEachSuperCyclone()
    {
        var (changes, native) = Charges(typeof(UwuFrictionScenario), BNpcBaseId.Garuda);
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 1, 2, 3 }));
        var cyclones = native.Timeline.Rows.Where(r => r["id"] == ActionId.SuperCyclone2.ToString() && r["kind"] == "ability").Select(At).ToArray();
        foreach (var change in changes)
            Assert.That(cyclones.Any(c => Math.Abs(change.At - c - UwuNativeUtils.ChargeLandsAfter) < 0.1f), $"{change} after {string.Join(", ", cyclones)}");
    }

    [Test]
    public void GarudaKeepsHerThreeChargesUntilTheMomentSheWakes()
    {
        var (changes, native) = Charges(typeof(UwuWakingGarudaScenario), BNpcBaseId.Garuda);
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 3, Woken }));
        Assert.That(changes[1].At, Is.EqualTo(19.0f).Within(0.05f));
        LooksWoken(native, "Garuda", changes[1].At, AwakeningLineId.GarudaWakes);
    }

    [Test]
    public void EachNailChargesIfritAndTheFourthWakesHim()
    {
        var (changes, native) = Charges(typeof(UwuInfernalNailsScenario), BNpcBaseId.Ifrit);
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 1, 2, 3, Woken }));
        Assert.That(changes.Select(c => c.At), Is.EqualTo(UwuInfernalNailsScenario.NailDiesAt.Select(t => t + UwuNativeUtils.ChargeLandsAfter)).Within(0.05f));
        LooksWoken(native, "Ifrit", changes[3].At, AwakeningLineId.IfritWakes);
    }

    [Test]
    public void TheSludgeChargesTitanEveryThreeSecondsUntilHeWakes([Values(0, 90, 180, 270)] int landing, [Values(1, -1)] int side)
    {
        var (changes, native) = Charges(typeof(UwuWakingTitanScenario), BNpcBaseId.Titan, options => options with { Overrides = Landing(landing, side) });
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 1, 2, 3, Woken }));
        Assert.That(changes.Select(c => c.At), Is.EqualTo(new[] { 46.1f, 49.1f, 52.1f, 55.1f }).Within(0.3f));
        LooksWoken(native, "Titan", changes[3].At, AwakeningLineId.TitanWakes);
    }

    [Test]
    public void AnOffTankWhoDragsTitanOutOfTheSludgeKeepsHimAsleep()
    {
        var aside = new UwuTitanFrame(0, 1).World2(-15f, -2f);
        var (changes, _) = Charges(typeof(UwuWakingTitanScenario), BNpcBaseId.Titan, options => options with
        {
            PlayerRole = PartyRole.OffTank,
            Overrides = Landing(0, 1),
            Takeovers = [new Takeover(49.5f, TeleportTo: aside)],
        });
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void WokenTitanWakesDuringTheFirstWeights()
    {
        var (changes, native) = Charges(typeof(UwuWokenTitanScenario), BNpcBaseId.Titan);
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 2, 3, Woken }));
        Assert.That(changes.Select(c => c.At), Is.EqualTo(new[] { 0f, 3f, 6f }).Within(0.1f));
        LooksWoken(native, "Titan", changes[2].At, AwakeningLineId.TitanWakes);
        Assert.That(SecondLandslides(native), Is.EqualTo(10));
    }

    [Test]
    public void ATitanDraggedOutOfTheSludgeFiresOnlyTheFirstLandslides()
    {
        var (changes, native) = Charges(typeof(UwuWokenTitanScenario), BNpcBaseId.Titan, options => options with
        {
            PlayerRole = PartyRole.OffTank,
            GodMode = true,
            Overrides = o => ((UwuWokenTitanStateOverrides)o).Landing = 0,
            Takeovers = [new Takeover(0.1f, TeleportTo: new(-15f, -2f))],
        }, mustPass: false);
        Assert.That(changes.Select(c => c.Charges), Is.EqualTo(new[] { 2 }));
        Assert.That(native.Timeline.Rows.Count(r => r["kind"] == "ability" && r["id"] == ActionId.LandslideBoss.ToString()), Is.EqualTo(2));
        Assert.That(SecondLandslides(native), Is.Zero);
    }

    [TestCase(typeof(UwuPredationScenario))]
    [TestCase(typeof(UwuAnnihilationScenario))]
    [TestCase(typeof(UwuSuppressionScenario))]
    [TestCase(typeof(UwuPrimalRouletteScenario))]
    public void EveryBossOfUltimasPhaseSpawnsWoken(Type scenario)
    {
        var (_, native) = Charges(scenario, BNpcBaseId.Titan, options => options with { StopAt = 2f });
        var woken = native.Timeline.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == StatusId.Woken.ToString()).ToArray();
        Assert.That(woken.Select(r => r["actor_name"].ToLowerInvariant()), Is.EquivalentTo(new[] { "garuda", "ifrit", "titan", "the ultima weapon" }));
        Assert.That(woken, Has.All.Matches<Dictionary<string, string>>(r => r["detail"].EndsWith("on_spawn")));
        foreach (var row in woken)
            Assert.That(row["detail"], Does.Contain(row["actor_name"].Contains("Ultima", StringComparison.OrdinalIgnoreCase) ? "param=97" : "param=0"));
    }

    private static Action<object> Landing(int landing, int side) => o =>
    {
        var overrides = (UwuWakingTitanStateOverrides)o;
        overrides.Landing = landing;
        overrides.HoleSide = side;
    };

    private static int SecondLandslides(FakeGame native)
        => native.Timeline.Rows.Count(r => r["kind"] == "ability" && r["id"] == ActionId.LandslideAwaken.ToString());

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);

    private static void LooksWoken(FakeGame native, string boss, float at, uint line)
    {
        var look = native.Timeline.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x3E" && r["actor_name"].Equals(boss, StringComparison.OrdinalIgnoreCase)).ToArray();
        Assert.That(look.Select(At), Is.EqualTo(new[] { at }).Within(0.05f));
        Assert.That(native.Timeline.Rows.Where(r => r["kind"] == "battle_talk" && r["id"] == line.ToString()).Select(At), Is.EqualTo(new[] { at }).Within(0.05f));
    }

    // Every change of the boss's charges, Woken counting as the fourth.
    private static ((float At, int Charges)[] Changes, FakeGame Native) Charges(Type scenario, uint boss,
        Func<ScenarioRunOptions, ScenarioRunOptions>? configure = null, bool mustPass = true)
    {
        FakeGame? native = null;
        var changes = new List<(float At, int Charges)>();
        var last = 0;
        var options = new ScenarioRunOptions
        {
            ConfigureNative = f => native = f,
            Probe = p =>
            {
                if (p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == boss) is not { } enemy) return;
                var now = enemy.HasStatus(StatusId.Woken) ? Woken : enemy.FindStatus(StatusId.AetheriallyCharged)?.Stacks ?? 0;
                if (now == last) return;
                last = now;
                changes.Add((p.Time, now));
            },
        };
        var run = ScenarioRun.Execute(scenario, 0, Random.Shared.Next(), configure?.Invoke(options) ?? options);
        if (mustPass) Assert.That(run.Passed, run.ToString);
        return ([.. changes], native!);
    }
}
