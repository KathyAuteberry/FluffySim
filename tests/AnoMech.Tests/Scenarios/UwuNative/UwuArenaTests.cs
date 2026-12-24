using AnoMech.Scenarios.UwuNative.WakingTitan;
using AnoMech.Scenarios.UwuNative.WokenTitan;

namespace AnoMech.Tests;

public class UwuArenaTests
{
    private const string PlayBeat = "0x19D";

    [Test]
    public void TitansFirstJumpShrinksTheArenaTo16()
        => Assert.That(Beats(typeof(UwuWakingTitanScenario), UwuWakingTitanScenario.JumpAt + 1f),
            Is.EqualTo(new[] { (UwuWakingTitanScenario.JumpAt, SimTimeline.Params(1, 2)) }).Using<(float, string)>(Close));

    [Test]
    public void WokenTitanStartsShrunkTo16AndHisJumpShrinksItTo12()
        => Assert.That(Beats(typeof(UwuWokenTitanScenario), UwuWokenTitanScenario.JumpAt + 1f),
            Is.EqualTo(new[] { (0f, SimTimeline.Params(1, 2)), (UwuWokenTitanScenario.JumpAt, SimTimeline.Params(16, 32)) }).Using<(float, string)>(Close));

    [Test]
    public void EveryPrimalPhaseRestoresTheZoneInArenaTheUltimaScenariosChange()
    {
        FakeGame? native = null;
        ScenarioRun.Execute(typeof(AnoMech.Scenarios.UwuNative.Friction.UwuFrictionScenario), 0, 7391, new() { StopAt = 1f, ConfigureNative = f => native = f });
        Assert.That(native!.Timeline.Rows.Where(r => r["kind"] == "director_data").Select(r => r["detail"]), Does.Contain("unknown=0 data=40"));
    }

    [Test]
    public void AnUltimaScenarioResetsTitansRingAndUltimasCharge()
        => Assert.That(Beats(typeof(AnoMech.Scenarios.UwuNative.Predation.UwuPredationScenario), 1f),
            Is.EqualTo(new[] { (0f, SimTimeline.Params(4, 8)), (0f, SimTimeline.Params(4, 8)) }).Using<(float, string)>(Close));

    [TestCase(typeof(AnoMech.Scenarios.UwuNative.Predation.UwuPredationScenario))]
    [TestCase(typeof(AnoMech.Scenarios.UwuNative.Annihilation.UwuAnnihilationScenario))]
    [TestCase(typeof(AnoMech.Scenarios.UwuNative.Suppression.UwuSuppressionScenario))]
    [TestCase(typeof(AnoMech.Scenarios.UwuNative.PrimalRoulette.UwuPrimalRouletteScenario))]
    public void AnUltimaScenarioRunFirstAfterZoneInSpawnsAndRevealsItsArena(Type scenario)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { StopAt = 2f, ConfigureNative = f => native = f });
        var rows = native!.Timeline.Rows;
        Assert.That(rows.Where(r => r["kind"] == "eobj_spawn").Select(r => r["detail"]),
            Has.Some.StartsWith($"layout=0x{AnoMech.Scenarios.Uwu.UwuConstants.EObjId.ArenaLayoutId:X} "));
        Assert.That(rows.Where(r => r["kind"] == "director_data").Select(r => r["detail"]), Does.Contain("unknown=0 data=01"));
    }

    private static bool Close((float At, string P) a, (float At, string P) b) => MathF.Abs(a.At - b.At) < 0.1f && a.P == b.P;

    private static (float, string)[] Beats(Type scenario, float until)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { StopAt = until, ConfigureNative = f => native = f });
        return native!.Timeline.Rows.Where(r => r["kind"] == "ac" && r["id"] == PlayBeat)
            .Select(r => (float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture), r["p"])).ToArray();
    }
}
