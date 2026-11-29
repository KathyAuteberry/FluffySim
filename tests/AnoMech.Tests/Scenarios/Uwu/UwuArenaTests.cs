using AnoMech.Scenarios.Uwu.MarioKart;
using AnoMech.Scenarios.Uwu.WakingTitan;
using AnoMech.Scenarios.Uwu.WokenTitan;

namespace AnoMech.Tests;

public class UwuArenaTests
{
    private const string PlayBeat = "0x19D";

    [Test]
    public void TitansFirstJumpShrinksTheArenaTo16()
        => Assert.That(Beats(typeof(UwuWakingTitanScenario), UwuWakingTitanScenario.JumpAt + 1f),
            Is.EqualTo(new[] { (UwuWakingTitanScenario.JumpAt, SimTimeline.Params(1, 2)) }).Using<(float, string)>(Close));

    [Test]
    public void WokenTitanStartsInTheArenaShrunkTo16()
        => Assert.That(Beats(typeof(UwuWokenTitanScenario), 1f), Is.EqualTo(new[] { (0f, SimTimeline.Params(1, 2)) }).Using<(float, string)>(Close));

    [Test]
    public void MarioKartsJumpShrinksTheArenaTo12()
        => Assert.That(Beats(typeof(UwuMarioKartScenario), UwuMarioKartScenario.JumpAt + 1f),
            Is.EqualTo(new[] { (0f, SimTimeline.Params(1, 2)), (UwuMarioKartScenario.JumpAt, SimTimeline.Params(16, 32)) }).Using<(float, string)>(Close));

    private static bool Close((float At, string P) a, (float At, string P) b) => MathF.Abs(a.At - b.At) < 0.1f && a.P == b.P;

    private static (float, string)[] Beats(Type scenario, float until)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { StopAt = until, ConfigureNative = f => native = f });
        return native!.Timeline.Rows.Where(r => r["kind"] == "ac" && r["id"] == PlayBeat)
            .Select(r => (float.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture), r["p"])).ToArray();
    }
}
