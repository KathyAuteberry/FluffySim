using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UwuNative;
using AnoMech.Scenarios.UwuNative.WakingTitan;
using AnoMech.Scenarios.UwuNative.WokenTitan;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

public class UwuGaolSludgeTests
{
    private static readonly UwuTitanFrame Frame = new(0, 1);
    private static readonly Vector2 NearSludge = At(UwuWakingTitanAi.GaolWaymarks[0]);

    [Test]
    public void NoBotEverStandsInSludge(
        [Values(typeof(UwuWakingTitanScenario), typeof(UwuWokenTitanScenario))] Type scenario,
        [Values] BotDifficulty difficulty, [Range(1, 12)] int seed)
    {
        var caught = new HashSet<string>();
        var run = ScenarioRun.Execute(scenario, 0, seed, new()
        {
            BotDifficulty = difficulty,
            Probe = p =>
            {
                foreach (var role in PerRole.All)
                    if (p.Member(role)?.HasStatus(StatusId.Sludge) == true) caught.Add($"{role} at {p.Time:F1}");
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(caught, Is.Empty);
    }

    [Test]
    public void APlayerWhoStaysInTheSludgeDiesWithinOneTick([Range(1, 5)] int seed)
    {
        float? gained = null;
        var run = InTheNearSludge(seed, 45f, null, p => gained ??= HoldsSludge(p) ? p.Time : null);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        Assert.That(run.Deaths[0].StatusId, Is.EqualTo(StatusId.Sludge));
        Assert.That(run.Deaths[0].Time - gained, Is.InRange(0f, UwuGaolSludge.Tick + 0.05f));
    }

    [Test]
    public void SteppingOutBeforeTheTickLiftsIt()
    {
        var (held, holdsAfter) = (false, true);
        var run = InTheNearSludge(1, 45f, 45.05f, p =>
        {
            held |= HoldsSludge(p);
            if (p.Crossed(45.2f)) holdsAfter = HoldsSludge(p);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That((held, holdsAfter), Is.EqualTo((true, false)));
    }

    // Woken Titan opens with its near sludge 8.0s old.
    [TestCase(4.5f, true)]
    [TestCase(UwuGaolSludge.FadesAfter - 8f + 0.1f, false)]
    public void SludgeHarmsOnlyUntilItFades(float enters, bool harms)
    {
        var held = false;
        ScenarioRun.Execute(typeof(UwuWokenTitanScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank,
            GodMode = true,
            Overrides = o => ((UwuWokenTitanStateOverrides)o).Landing = 0,
            Takeovers = [new Takeover(enters, NearSludge)],
            StopAt = 12f,
            Probe = p => held |= HoldsSludge(p),
        });
        Assert.That(held, Is.EqualTo(harms));
    }

    private static ScenarioRun InTheNearSludge(int seed, float enters, float? leaves, Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, seed, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => (((UwuWakingTitanStateOverrides)o).Landing, ((UwuWakingTitanStateOverrides)o).HoleSide) = (0, 1),
            Takeovers = [new Takeover(enters, NearSludge), .. leaves is { } at ? [new Takeover(at, At(new(9f, -12.5f)))] : Array.Empty<Takeover>()],
            WriteArtifactsOnFailure = false,
            Probe = probe,
        });

    private static bool HoldsSludge(ScenarioProbe p) => p.Member(PartyRole.MainTank)?.HasStatus(StatusId.Sludge) == true;

    private static Vector2 At(Vector2 local) => Frame.World2(local.X, local.Y);
}
