using AnoMech.Core.Game;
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

    // Attack 1 on Titan's side, attack 2 on waymark 1, attack 3 on the far side, whose gaol blows up first.
    [Test]
    public void TheGaolsStandOnTheWaymarksInMarkerOrder([Values(0, 90, 180, 270)] int landing, [Values(1, -1)] int side,
        [Values] AnoMech.Core.Game.Ai.BotDifficulty difficulty, [Range(1, 6)] int seed)
    {
        System.Numerics.Vector3 Mark(WaymarkSlot slot) => ElementalWaymarks.Single(w => w.Slot == slot).Offset;
        WaymarkSlot[] around = [WaymarkSlot.A, WaymarkSlot.B,
            WaymarkSlot.C, WaymarkSlot.D];
        var expected = new[] { Mark(around[landing / 90]), Mark(WaymarkSlot.One), Mark(around[(landing / 90 + 2) % 4]) };
        float[]? off = null;
        var freed = new float?[3];
        AnoMech.Core.SimObjects.SimCharacter[] prisoners = [];
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, seed, new()
        {
            BotDifficulty = difficulty,
            Overrides = o => (((UwuWakingTitanStateOverrides)o).Landing, ((UwuWakingTitanStateOverrides)o).HoleSide) = (landing, side),
            Probe = p =>
            {
                if (p.Crossed(UwuWakingTitanScenario.GaolsAt - 0.2f)) prisoners = NativeSigns.Bearers(p.World).OrderBy(b => b.Key).Select(b => b.Value).ToArray();
                if (p.Crossed(UwuWakingTitanScenario.GaolsAt + 0.3f))
                    off = prisoners.Select((m, i) => System.Numerics.Vector3.Distance(m.Position, expected[i])).ToArray();
                if (p.Time <= UwuWakingTitanScenario.GaolsAt + 0.3f) return;
                for (var i = 0; i < prisoners.Length; i++)
                    if (freed[i] == null && !prisoners[i].HasStatus(StatusId.Fetters)) freed[i] = p.Time;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(off, Has.Length.EqualTo(3).And.All.LessThan(0.6f));
        Assert.That((freed[2] < freed[1], freed[1] < freed[0]), Is.EqualTo((true, true)));
    }

    [Test]
    public void APlayerWhoStaysOnTitansLandingSpotDiesToGeocrush()
        => Negative<UwuWakingTitanScenario>(MeleeDpsA)
            .Overrides<UwuWakingTitanStateOverrides>(o => o.Landing = 0)
            .TeleportAt(UwuWakingTitanScenario.JumpAt, to: new(0f, -12f))
            .ShouldKill(ActionId.Geocrush, MeleeDpsA);

    [Test]
    public void APlayerStillInTheHoleDiesToTheLastBoulder()
        => Negative<UwuWakingTitanScenario>(OffTank)
            .Overrides<UwuWakingTitanStateOverrides>(o => (o.Landing, o.HoleSide) = (0, 1))
            .TeleportAt(UwuWakingTitanScenario.HoleBoulderAt, to: UwuWakingTitanScenario.HoleSpot + new System.Numerics.Vector2(2.5f, 0f))
            .ShouldKill(ActionId.Bury, OffTank);

    [Test]
    public void TheMarkersStandFromTheRockThrowUntilTheGaolsLand([Values] AnoMech.Core.Game.Ai.BotDifficulty difficulty, [Range(1, 40)] int seed)
    {
        float? marked = null;
        var lost = false;
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, seed, new()
        {
            PlayerRole = (AnoMech.Core.Game.Party.PartyRole)(seed % 8),
            BotDifficulty = difficulty,
            Probe = p =>
            {
                if (p.Time >= UwuWakingTitanScenario.GaolsAt) return;
                var all = NativeSigns.Bearers(p.World).Count == 3;
                if (all) marked ??= p.Time;
                lost |= marked != null && !all;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(marked, Is.InRange(UwuWakingTitanScenario.RockThrowAt, UwuWakingTitanScenario.RockThrowAt + 0.2f));
        Assert.That(lost, Is.False);
    }

    [Test]
    public void ThePlayerCanAskForAGaolOrRefuseOne([Values] bool wanted, [Range(1, 7)] int seat, [Range(1, 6)] int seed)
    {
        var role = (AnoMech.Core.Game.Party.PartyRole)seat;
        var gaoled = false;
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, seed, new()
        {
            PlayerRole = role,
            Overrides = o => ((UwuWakingTitanStateOverrides)o).Gaol[role] = wanted,
            Probe = p => gaoled |= p.Member(role)?.HasStatus(StatusId.Fetters) == true,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(gaoled, Is.EqualTo(wanted));
    }

    [Test]
    public void AHostCantGaolTheMainTankOrTooManySeats()
    {
        AnoMech.Scenarios.PerRole.ForceSeats = true;
        try
        {
            var mainTank = new UwuWakingTitanStateOverrides();
            mainTank.Gaol[MainTank] = true;
            var four = new UwuWakingTitanStateOverrides();
            foreach (var role in new[] { OffTank, RegenHealer, ShieldHealer, CasterDps }) four.Gaol[role] = true;
            var threeOfThem = new UwuWakingTitanStateOverrides();
            foreach (var role in new[] { OffTank, RegenHealer, ShieldHealer }) threeOfThem.Gaol[role] = true;
            Assert.That((mainTank.Validate().Any, four.Validate().Any, threeOfThem.Validate().Any), Is.EqualTo((true, true, false)));
        }
        finally { AnoMech.Scenarios.PerRole.ForceSeats = false; }
    }

    [Test]
    public void TheThreeGaolTargetsGetMarkers()
    {
        IReadOnlyDictionary<AnoMech.Core.Native.Interfaces.Sign, AnoMech.Core.SimObjects.SimCharacter>? marks = null;
        var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (!p.Crossed(UwuWakingTitanScenario.RockThrowAt + 0.5f)) return;
                marks = NativeSigns.Bearers(p.World);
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

    private static IEnumerable<TestCaseData> MainTankPositions() =>
        from difficulty in Enum.GetValues<AnoMech.Core.Game.Ai.BotDifficulty>()
        from side in new[] { 1, -1 }
        from aim in Enumerable.Range(0, 24).Select(i => i * 15)
        select new TestCaseData(difficulty, side, aim);

    // Titan's lines follow the main tank, and the gaols blow up right after the second set: a bot's
    // way out of the lines mustn't end beside a gaol.
    [TestCaseSource(nameof(MainTankPositions))]
    public void NoBotDiesWhereverTheMainTankAimsTheLandslides(AnoMech.Core.Game.Ai.BotDifficulty difficulty, int side, int aim)
    {
        for (var i = 0; i < 4; i++)
        {
            var firstAim = Random.Shared.Next(360);
            var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new()
            {
                PlayerRole = MainTank,
                BotDifficulty = difficulty,
                Overrides = o =>
                {
                    var overrides = (UwuWakingTitanStateOverrides)o;
                    overrides.Landing = 0;
                    overrides.HoleSide = side;
                },
                Takeovers = [new Takeover(UwuWakingTitanScenario.LandslideAt[0] - 1f, TeleportTo: BesideTitan(firstAim)),
                    new Takeover(UwuWakingTitanScenario.LandslideAt[1] - 1f, TeleportTo: BesideTitan(aim))],
                StopAt = UwuWakingTitanScenario.TumultAt + 5f,
            });
            Assert.That(run.Deaths.Where(d => d.Role != MainTank), Is.Empty, () => $"first set aimed at {firstAim}: {run}");
        }
    }

    private static System.Numerics.Vector2 BesideTitan(float aim)
    {
        var angle = float.DegreesToRadians(aim);
        return new(1.9f * float.Sin(angle), -14f + 1.9f * float.Cos(angle));
    }

    [Test]
    public void NobodyDiesWhicheverSeatThePlayerTakes(
        [Values] AnoMech.Core.Game.Ai.BotDifficulty difficulty, [Values] AnoMech.Core.Game.Party.PartyRole seat)
    {
        for (var i = 0; i < 4; i++)
        {
            var run = ScenarioRun.Execute(typeof(UwuWakingTitanScenario), 0, Random.Shared.Next(), new() { PlayerRole = seat, BotDifficulty = difficulty });
            Assert.That(run.Passed, run.ToString);
        }
    }
}
