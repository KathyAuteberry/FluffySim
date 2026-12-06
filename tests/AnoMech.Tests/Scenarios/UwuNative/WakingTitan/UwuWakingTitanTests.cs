using AnoMech.Scenarios.UwuNative.WakingTitan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

public class UwuWakingTitanTests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from landing in new[] { 0, 90, 180, 270 }
        from side in new[] { 1, -1 }
        select new TestCaseData(landing, side);

    [TestCaseSource(nameof(Rolls))]
    public void TheHoleBoulderChainsAllThreeGaols(int landing, int side)
    {
        var sludge = 0;
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuWakingTitanStateOverrides)o;
                overrides.Landing = landing;
                overrides.HoleSide = side;
            },
            Probe = p =>
            {
                if (p.Crossed(UwuWakingTitanScenario.HoleBurstHitAt + 4f))
                    sludge = p.World.Children.OfType<global::AnoMech.Core.SimObjects.SimEventObject>().Count(e => e.EObjRowId == EObjId.GaolSludge && e.IsAlive);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(sludge, Is.EqualTo(3), run.ToString);
    }

    [Test]
    public void APlayerWhoStaysOnTitansLandingSpotDiesToGeocrush()
        => Negative<UwuWakingTitanScenario>(MeleeDpsA)
            .Overrides<UwuWakingTitanStateOverrides>(o => o.Landing = 0)
            .TeleportAt(UwuWakingTitanScenario.JumpAt, to: new(0f, -12f))
            .ShouldKill(ActionId.Geocrush, MeleeDpsA);

    [Test]
    public void TheThreeGaolTargetsGetSoftMarkers()
    {
        IReadOnlyDictionary<AnoMech.Core.Native.Interfaces.Sign, AnoMech.Core.SimObjects.SimCharacter>? marks = null;
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (!p.Crossed(UwuWakingTitanScenario.RockThrowAt + 0.5f)) return;
                marks = p.World.SoftMarkers.Assigned.ToDictionary(kv => kv.Key, kv => kv.Value);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(marks!.Keys, Is.EqualTo(new[] { AnoMech.Core.Native.Interfaces.Sign.Attack1, AnoMech.Core.Native.Interfaces.Sign.Attack2, AnoMech.Core.Native.Interfaces.Sign.Attack3 }));
        Assert.That(marks.Values, Is.Unique);
    }

    // Titan north at (0,-14); a MT who aims him anywhere, even at the party's spot, mustn't get the
    // bots killed by either Landslide.
    [TestCase(7.9f, -12.7f)]
    [TestCase(-7.9f, -12.7f)]
    [TestCase(0f, -6f)]
    [TestCase(5f, -7f)]
    [TestCase(-3f, -5.5f)]
    public void BotsStepOutOfTheLandslidesWhereverTheMainTankAimsTitan(float x, float z)
    {
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new()
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (UwuWakingTitanStateOverrides)o;
                overrides.Landing = 0;
                overrides.HoleSide = 1;
            },
            Takeovers = [new Takeover(UwuWakingTitanScenario.LandslideAt[0] - 1f, TeleportTo: new(x, z)),
                new Takeover(UwuWakingTitanScenario.LandslideAt[1] - 1f, TeleportTo: new(-x, z))],
        });
        Assert.That(run.Deaths.Where(d => d.Role != MainTank && d.Cause.Contains("Landslide")), Is.Empty, run.ToString);
    }
}
