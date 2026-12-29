using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.UcobNative;
using AnoMech.Scenarios.UcobNative.Adds;
using AnoMech.Scenarios.UcobNative.Blackfire;
using AnoMech.Scenarios.UcobNative.Exaflares;
using AnoMech.Scenarios.UcobNative.Fellruin;
using AnoMech.Scenarios.UcobNative.GoldenBahamut;
using AnoMech.Scenarios.UcobNative.GrandOctet;
using AnoMech.Scenarios.UcobNative.Heavensfall;
using AnoMech.Scenarios.UcobNative.HeavensfallTrio;
using AnoMech.Scenarios.UcobNative.NaelDivebombs;
using AnoMech.Scenarios.UcobNative.NaelLines;
using AnoMech.Scenarios.UcobNative.Quickmarch;
using AnoMech.Scenarios.UcobNative.SeventhUmbralEra;
using AnoMech.Scenarios.UcobNative.Tenstrike;
using AnoMech.Scenarios.UcobNative.Twintania;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UcobNativeTests
{
    [Test]
    public void AnOrbTakenOutsideANeurolinkKillsItsPlayer()
        => Negative<UcobTwintaniaScenario>(MeleeDpsA)
            .Overrides<UcobTwintaniaStateOverrides>(o => o.FirstHatch = MeleeDpsA)
            .TeleportAt(UcobTwintaniaScenario.FirstHatchSpawns + 4.4f, to: new(10f, -6f))
            .ShouldKillSomeone(ActionId.DeepHatch);

    [Test]
    public void AThermionicBurstKillsWhoeverStandsInIt()
        => Negative<UcobHeavensfallScenario>(MeleeDpsA)
            .Overrides<UcobHeavensfallStateOverrides>(o => o.FirstBurstOnTheCardinals = true)
            .TeleportAt(UcobHeavensfallScenario.FirstBurstAt + 2.5f, to: new(0f, 14f))
            .ShouldKill(ActionId.ThermionicBurst, MeleeDpsA);

    [TestCase(true)]
    [TestCase(false)]
    public void HeavensfallsSecondConesFillTheGapsOfTheFirst(bool firstOnTheCardinals)
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobHeavensfallScenario), 0, 5, new()
        {
            ConfigureNative = game => native = game,
            Overrides = o => ((UcobHeavensfallStateOverrides)o).FirstBurstOnTheCardinals = firstOnTheCardinals,
        });
        Assert.That(run.Passed, run.ToString);
        var slots = native!.Timeline.Rows.Where(r => r["kind"] == "cast" && r["id"] == ActionId.ThermionicBurst.ToString())
            .Select(r => ((int)MathF.Round(float.RadiansToDegrees(Number(r["rot"])) / 22.5f) + 16) % 16).ToArray();
        Assert.That(slots, Has.Length.EqualTo(16));
        Assert.That(slots, Is.Unique);
        Assert.That(slots[..8].Select(s => s % 2), Is.All.EqualTo(firstOnTheCardinals ? 0 : 1));
    }

    private static float Number(string value) => float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    [Test]
    public void IronChariotKillsWhoeverStaysUnderNael()
        => Negative<UcobNaelLinesScenario>(MeleeDpsA)
            .Overrides<UcobNaelLinesStateOverrides>(o => o.FirstLineChariot = true)
            .TeleportAt(UcobNaelLinesScenario.FirstLineEndsAt - 0.5f, to: new(0f, 2f))
            .ShouldKill(ActionId.IronChariot, MeleeDpsA);

    [Test]
    public void LunarDynamoKillsWhoeverStaysFarFromNael()
        => Negative<UcobNaelLinesScenario>(MeleeDpsA)
            .TeleportAt(UcobNaelLinesScenario.DynamoAt - 0.3f, to: new(0f, 12f))
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    [Test]
    public void CalamitousBlazeKillsThePartyWithoutATankLimitBreak()
        => Negative<UcobSeventhUmbralEraScenario>(MeleeDpsA)
            .At(1f, p => p.World.Party.LimitBreak.Set(0f))
            .ShouldKill(ActionId.CalamitousBlaze, AllBut());

    [Test]
    public void TheSeventhUmbralEraPushesPlayersFarFromTheCentreIntoTheWall()
        => Negative<UcobSeventhUmbralEraScenario>(MeleeDpsA)
            .TeleportAt(UcobSeventhUmbralEraScenario.HitAt - 0.5f, to: new(0f, 14f))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    [Test]
    public void StandingInTheMiddleOfTheQuickmarchDivesKills()
        => Negative<UcobQuickmarchScenario>(MeleeDpsA)
            .Overrides<UcobQuickmarchStateOverrides>(o => o.Bearing = 0)
            .TeleportAt(UcobQuickmarchScenario.DivesHitAt - 0.5f, to: new(0f, 0f))
            .ShouldKill(ActionId.MegaflareDive, MeleeDpsA);

    [Test]
    public void StayingOnTheTwisterSpotKills()
        => Negative<UcobQuickmarchScenario>(MeleeDpsA)
            .FreezeAt(UcobQuickmarchScenario.DivesHitAt)
            .Seed(TwisterOnMeleeSeed)
            .ShouldKillSomeone(ActionId.TwisterExplosion);

    private static int TwisterOnMeleeSeed => Enumerable.Range(1, 500)
        .First(s => new UcobQuickmarchState(new AnoMech.Scenarios.Rng(s), new()).Twisters.Take(4).Contains(MeleeDpsA));

    [Test]
    public void AnEmptyBlackfireTowerKillsTheParty()
        => Negative<UcobBlackfireScenario>(OffTank)
            .Overrides<UcobBlackfireStateOverrides>(o => o.MainTankMarked = true)
            .TeleportAt(UcobBlackfireScenario.TowersAt + 7f, to: new(0f, 0f))
            .ShouldKillSomeone(ActionId.MegaflareStrike);

    [Test]
    public void AethericProfusionKillsOutsideTheNeurolinks()
        => Negative<UcobFellruinScenario>(MeleeDpsA)
            .TeleportAt(UcobFellruinScenario.ProfusionHitsAt - 0.5f, to: new(0f, 0f))
            .ShouldKill(ActionId.AethericProfusion, MeleeDpsA);

    [Test]
    public void TheHeavensfallTrioConesKill()
    {
        var seed = 11;
        var first = new UcobHeavensfallTrioState(new AnoMech.Scenarios.Rng(seed), new()).FirstBurst;
        var spot = UcobNativeSpawn.Polar2(first, 14f);
        Negative<UcobHeavensfallTrioScenario>(MeleeDpsA)
            .Seed(seed)
            .TeleportAt(UcobHeavensfallTrioScenario.FirstBurstAt + 2.5f, to: spot)
            .ShouldKill(ActionId.ThermionicBurst, MeleeDpsA);
    }

    [Test]
    public void AnEmptyHeavensfallTowerKillsTheParty()
        => Negative<UcobHeavensfallTrioScenario>(MeleeDpsA)
            .TeleportAt(UcobHeavensfallTrioScenario.TowersAt + 7f, to: new(0f, 13f))
            .ShouldKillSomeone(ActionId.MegaflareStrike);

    [Test]
    public void TwoEarthShakersOnOnePlayerKill()
        => Negative<UcobTenstrikeScenario>(MeleeDpsA)
            .Overrides<UcobTenstrikeStateOverrides>(o => o.FirstEarthShaker = MeleeDpsA)
            .TeleportAt(UcobTenstrikeScenario.FirstEarthShakersAt - 0.3f, to: new(0f, 15f))
            .MoveBotAt(UcobTenstrikeScenario.FirstEarthShakersAt - 2f, OffTank, new(1f, 15f))
            .ShouldKillSomeone(ActionId.EarthShaker);

    [Test]
    public void TenstrikeMarksTheOtherFourForTheSecondEarthShakers([Range(1, 20)] int seed)
    {
        var state = new UcobTenstrikeState(new Rng(seed), new());
        Assert.That(state.FirstEarthShakers.Concat(state.SecondEarthShakers), Is.EquivalentTo(PerRole.All));
    }

    [Test]
    public void GrandOctetDragonsDiveAwayFromACardinalBahamutCounterClockwise()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var state = new UcobGrandOctetState(new Rng(seed), new());
            var turns = state.Dragons.Select(d => (state.DiveDirection * (d.Bearing - state.BahamutBearing) + 360) % 360).ToArray();
            Assert.That(turns, Is.Ordered);
            Assert.That(state.DiveDirection, Is.EqualTo(state.BahamutBearing % 90 == 0 ? -1 : 1));
            Assert.That(state.Towers.Distinct().Count(), Is.EqualTo(4));
            Assert.That(state.Stack.Count(r => r.IsTank()), Is.EqualTo(1));
        }
    }

    [Test]
    public void TwintaniaTakesAnyGrandOctetSlotButBahamuts()
    {
        var offsets = Enumerable.Range(0, 400).Select(s => new UcobGrandOctetState(new Rng(s), new()))
            .Select(s => (s.TwintaniaBearing - s.BahamutBearing + 360) % 360).Distinct();
        Assert.That(offsets, Is.EquivalentTo(new[] { 45, 90, 135, 180, 225, 270, 315 }));
    }

    private static IEnumerable<TestCaseData> OctetLayouts() =>
        from bahamut in UcobNativeSettings.Bearings
        select new TestCaseData(bahamut.Item1);

    [TestCaseSource(nameof(OctetLayouts))]
    public void BotsClearGrandOctetFromEveryBahamutSpot(int bahamut)
    {
        for (var i = 0; i < 4; i++)
        {
            var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGrandOctetScenario), 0, Random.Shared.Next(), new()
            {
                Overrides = o => ((UcobGrandOctetStateOverrides)o).BahamutBearing = bahamut,
            });
            Assert.That(run.Passed, run.ToString);
        }
    }

    [TestCaseSource(nameof(OctetLayouts))]
    public void BotsClearGrandOctetWithTwintaniaOppositeBahamut(int bahamut)
    {
        void Force(object o) => ((UcobGrandOctetStateOverrides)o).BahamutBearing = bahamut;
        var overrides = new UcobGrandOctetStateOverrides();
        Force(overrides);
        foreach (var seed in Enumerable.Range(0, 500).Where(s => new UcobGrandOctetState(new Rng(s), overrides).TwintaniaBearing == (bahamut + 180) % 360).Take(4))
        {
            FakeGame? native = null;
            var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGrandOctetScenario), 0, seed, new()
            {
                ConfigureNative = game => native = game,
                Overrides = Force,
            });
            Assert.That(run.Passed, run.ToString);
            var dive = native!.Timeline.Rows.First(r => r["kind"] == "cast" && r["id"] == ActionId.TwistingDive.ToString());
            var opposite = UcobNativeSpawn.Polar(bahamut + 180, UcobGrandOctetScenario.RimRadius);
            Assert.That(new Vector2(Number(dive["x"]), Number(dive["z"])), Is.EqualTo(new Vector2(opposite.X, opposite.Z)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 1f));
        }
    }

    private static IEnumerable<TestCaseData> AddsLayouts() =>
        from first in UcobAddsState.Lines
        from second in UcobAddsState.Lines
        where UcobAddsState.OpensWithDynamo(first) != UcobAddsState.OpensWithDynamo(second)
        from unmarked in UcobAddsState.Dps
        select new TestCaseData(first, second, unmarked);

    [TestCaseSource(nameof(AddsLayouts))]
    public void BotsClearTheAddsPhaseWithEveryPairOfLinesAndUnmarkedDps(ushort first, ushort second, PartyRole unmarked)
    {
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobAddsScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UcobAddsStateOverrides)o;
                overrides.FirstLine = first;
                overrides.SecondLine = second;
                overrides.FirstUnmarked = unmarked;
                overrides.SecondUnmarked = unmarked;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void NaelsSecondAddsLineOpensWithTheOtherOfDynamoAndChariot()
    {
        for (var seed = 0; seed < 64; seed++)
        {
            var state = new UcobAddsState(new Rng(seed), new() { SecondLine = seed % 2 == 0 ? NpcYellId.DynamoThenRavenThenBeam : null });
            Assert.That(UcobAddsState.OpensWithDynamo(state.LineYells[1]), Is.Not.EqualTo(UcobAddsState.OpensWithDynamo(state.LineYells[0])));
        }
    }

    [Test]
    public void DeathSentenceComesBeforeRavensbeakInTheSecondAddsLoopOnly()
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobAddsScenario), 0, 5, new() { ConfigureNative = game => native = game });
        Assert.That(run.Passed, run.ToString);
        float[] CastsOf(uint action) => native!.Timeline.Rows.Where(r => r["kind"] == "cast" && r["id"] == action.ToString()).Select(r => Number(r["t"])).ToArray();
        var gaps = CastsOf(ActionId.Ravensbeak).Zip(CastsOf(ActionId.DeathSentence), (nael, twintania) => nael - twintania).ToArray();
        Assert.That(gaps, Has.Length.EqualTo(2));
        Assert.That(gaps[0], Is.EqualTo(0f).Within(0.05f));
        Assert.That(gaps[1], Is.EqualTo(0.74f).Within(0.05f));
    }

    [Test]
    public void StandingInLunarDynamosRingKills()
        => Negative<UcobAddsScenario>(MainTank)
            .Overrides<UcobAddsStateOverrides>(o => o.FirstLine = NpcYellId.DynamoThenChariotThenRaven)
            .MoveBotAt(UcobAddsScenario.LineAt[0][0] - 0.3f, MeleeDpsA, new(-6f, -4f))
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    [Test]
    public void LeavingTheSouthNeurolinkBeforeItsHatchWipes()
        => Negative<UcobAddsScenario>(MainTank)
            .Overrides<UcobAddsStateOverrides>(o => o.FirstUnmarked = CasterDps)
            .MoveBotAt(UcobAddsScenario.HatchesAt[0] + 7.8f, PhysRangedDps, new(3f, 12f))
            .ShouldKillSomeone(ActionId.DeepHatch);

    [Test]
    public void AnEmptyGrandOctetTowerKills()
        => Negative<UcobGrandOctetScenario>(MainTank)
            .Overrides<UcobGrandOctetStateOverrides>(o => o.TwintaniaBait = CasterDps)
            .Seed(1)
            .MoveBotAt(UcobGrandOctetScenario.TowersAt + 6f, MeleeDpsA, new(0f, 0f))
            .ShouldKillSomeone(ActionId.MegaflareStrike);

    [Test]
    public void StandingInFrontOfADivingDragonKills()
    {
        const int seed = 3;
        var dragon = new UcobNaelDivebombsState(new AnoMech.Scenarios.Rng(seed), new()).Dragons[0];
        Negative<UcobNaelDivebombsScenario>(OffTank)
            .Seed(seed)
            .TeleportAt(UcobNaelDivebombsScenario.DivesAt[0] + 3.6f, to: UcobNativeSpawn.Polar2(dragon.Bearing, 22f))
            .ShouldKillSomeone((uint)(ActionId.CauterizeFirehorn + (int)dragon.Dragon));
    }

    [Test]
    public void NaelSaysEachOfHerThreeLinesHerself()
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobNaelLinesScenario), 0, 5, new()
        {
            ConfigureNative = game => native = game,
            Overrides = o =>
            {
                var nael = (UcobNaelLinesStateOverrides)o;
                (nael.FirstLineChariot, nael.SecondLineChariot, nael.ThirdLineChariot) = (true, false, true);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(native!.Timeline.Rows.Where(r => r["kind"] == "npc_yell").Select(r => r["id"]),
            Is.EqualTo(new[] { NpcYellId.DynamoThenChariot, NpcYellId.BeamThenDynamo, NpcYellId.RavenThenChariot }.Select(y => y.ToString())));
    }

    [Test]
    public void NaelPicksNobodyTwiceForADoomALightningAWingOrAFire([Range(1, 20)] int seed)
    {
        var state = new UcobNaelLinesState(new AnoMech.Scenarios.Rng(seed), new());
        Assert.Multiple(() =>
        {
            Assert.That(state.Dooms.SelectMany(d => d), Is.EquivalentTo(PerRole.All));
            Assert.That(state.Lightnings.SelectMany(l => l), Is.EquivalentTo(PerRole.All));
            Assert.That(state.Wings, Is.EquivalentTo(PerRole.All));
            Assert.That(state.Fires, Is.Unique.And.Count.EqualTo(4));
        });
    }

    [TestCase(UcobSecondPush.BeforeTheHatch, 2)]
    [TestCase(UcobSecondPush.BeforeTheTwister, 2)]
    [TestCase(UcobSecondPush.AfterTheTwister, 3)]
    public void TwintaniaClearsForEverySecondPush(UcobSecondPush push, int twisters)
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobTwintaniaScenario), 0, 7, new()
        {
            ConfigureNative = game => native = game,
            Overrides = o => ((UcobTwintaniaStateOverrides)o).SecondPush = push,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(native!.Timeline.Rows.Count(r => r["kind"] == "cast" && r["id"] == ActionId.Twister.ToString()), Is.EqualTo(twisters));
    }

    private static IEnumerable<TestCaseData> ExaflareDirections() =>
        from direction in Direction.All
        select new TestCaseData(direction.Index());

    [TestCaseSource(nameof(ExaflareDirections))]
    public void BotsDodgeExaflaresTogetherInEveryDirection(int direction)
    {
        for (var seed = 0; seed < 8; seed++)
        {
            var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobExaflaresScenario), 0, seed, new()
            {
                Overrides = o => ((UcobExaflaresStateOverrides)o).Direction = Direction.All[direction],
            });
            Assert.That(run.Passed, run.ToString);
        }
    }

    [TestCaseSource(nameof(ExaflareDirections))]
    public void BotsClearTheGoldenBahamutPhase(int direction)
    {
        for (var seed = 0; seed < 3; seed++)
        {
            var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGoldenBahamutScenario), 0, seed * 31 + direction, new()
            {
                Overrides = o =>
                {
                    var directions = ((UcobGoldenBahamutStateOverrides)o).ExaflareDirections;
                    for (var i = 0; i < directions.Length; i++)
                        directions[i] = Direction.All[(direction + 3 * i) % Direction.All.Count];
                },
            });
            Assert.That(run.Passed, run.ToString);
        }
    }

    // Become Golden's own animation hides his model; only the "show" one brings it back.
    [Test]
    public void GoldenBahamutIsShownAgainAfterBecomingGoldenAndBeforeHeCanBeTargeted()
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGoldenBahamutScenario), 0, 3, new() { ConfigureNative = game => native = game });
        Assert.That(run.Passed, run.ToString);
        static float Time(IReadOnlyDictionary<string, string> row) => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);
        var rows = native!.Timeline.Rows;
        var hides = rows.Single(r => r["kind"] == "ability" && r["id"] == ActionId.BecomeGolden.ToString());
        var shows = rows.Where(r => r["kind"] == "ac" && r["id"] == "0x197" && r["actor"] == hides["actor"]).ToArray();
        var targetable = rows.Last(r => r["kind"] == "ac" && r["id"] == "0x36" && r["actor"] == hides["actor"] && Time(r) < 20f);
        Assert.That(shows, Has.Length.EqualTo(1));
        Assert.That(shows[0]["p"], Is.EqualTo($"0x{TimelineId.GoldenBahamutAppears:X}"));
        Assert.That(Time(shows[0]) - Time(hides), Is.EqualTo(10.95f).Within(0.1f));
        Assert.That(targetable["p"], Is.EqualTo("0x1"));
        Assert.That(Time(targetable), Is.GreaterThan(Time(shows[0])));
    }

    [Test]
    public void GoldenBahamutFallsWhileCastingHisEnrage()
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGoldenBahamutScenario), 0, 3, new() { ConfigureNative = game => native = game });
        Assert.That(run.Passed, run.ToString);
        var rows = native!.Timeline.Rows;
        Assert.That(rows.Count(r => r["kind"] == "cast" && r["id"] == ActionId.MornAfahEnrage.ToString()), Is.EqualTo(1));
        Assert.That(rows.Count(r => r["kind"] == "ability" && r["id"] == ActionId.MornAfahEnrage.ToString()), Is.Zero);
    }

    [Test]
    public void AnExaflareKillsWhoeverStaysInItsLane()
        => Negative<UcobExaflaresScenario>(MeleeDpsA)
            .Overrides<UcobExaflaresStateOverrides>(o => o.Direction = Direction.N)
            .TeleportAt(UcobExaflaresScenario.ExaflareAt + 1f, to: new(0f, 0f))
            .ShouldKill(ActionId.ExaflareRest, MeleeDpsA);

    [Test]
    public void AkhMornKillsADpsWhoJoinsTheTanks()
        => Negative<UcobGoldenBahamutScenario>(MeleeDpsA)
            .TeleportAt(UcobGoldenBahamutScenario.AkhMornAt[0] - 0.5f, to: new(0f, 8.75f))
            .ShouldKill(ActionId.AkhMorn, MeleeDpsA);

    [Test]
    public void StayingInAMegaflarePuddleKillsADps()
    {
        var seed = Enumerable.Range(1, 500).First(s => new UcobHeavensfallTrioState(new Rng(s), new()).Puddles.Contains(MeleeDpsA));
        Negative<UcobHeavensfallTrioScenario>(MeleeDpsA)
            .Seed(seed)
            .FreezeAt(UcobHeavensfallTrioScenario.PuddlesAt)
            .ShouldKill(ActionId.MegaflarePuddle, MeleeDpsA);
    }

    [TestCase(typeof(UcobHeavensfallTrioScenario))]
    [TestCase(typeof(UcobQuickmarchScenario))]
    public void BotsLeaveTheMegaflarePuddles(Type scenario)
    {
        for (var seed = 0; seed < 24; seed++)
        {
            var run = AnoMech.Tests.ScenarioRun.Execute(scenario, 0, seed);
            Assert.That(run.Passed, run.ToString);
        }
    }

    [Test]
    public void NobodyCrossesTheMiddleOnceTheTenstrikeOrbsAppear()
    {
        for (var seed = 0; seed < 24; seed++)
        {
            var nearest = float.MaxValue;
            var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobTenstrikeScenario), 0, seed, new()
            {
                StopAt = UcobTenstrikeScenario.SecondOrbsAt + 5f,
                Probe = p =>
                {
                    if (p.Time < UcobTenstrikeScenario.FirstOrbsAt) return;
                    foreach (var role in PerRole.All)
                        if (p.Member(role) is { } member) nearest = MathF.Min(nearest, UcobHazards.Flat(member.Position, Vector3.Zero));
                },
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(nearest, Is.GreaterThan(2.2f), $"seed {seed}");
        }
    }

    [Test]
    public void TheEarthShakersComeFromHelpersThatNeverCastAMeteorStream()
    {
        FakeGame? native = null;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobTenstrikeScenario), 0, 3, new() { ConfigureNative = game => native = game });
        Assert.That(run.Passed, run.ToString);
        string[] Casters(uint action) => native!.Timeline.Rows.Where(r => r["kind"] == "ability" && r["id"] == action.ToString()).Select(r => r["actor"]).ToArray();
        Assert.That(Casters(ActionId.MeteorStream), Has.Length.EqualTo(8));
        Assert.That(Casters(ActionId.EarthShaker), Has.Length.EqualTo(8));
        Assert.That(Casters(ActionId.EarthShaker).Intersect(Casters(ActionId.MeteorStream)), Is.Empty);
    }

    [TestCaseSource(nameof(OctetLayouts))]
    public void GrandOctetIsRunAroundTheRimWithASprintNearTheEnd(int bahamut)
    {
        var nearest = float.MaxValue;
        var sprinting = 0;
        var run = AnoMech.Tests.ScenarioRun.Execute(typeof(UcobGrandOctetScenario), 0, bahamut, new()
        {
            Overrides = o => ((UcobGrandOctetStateOverrides)o).BahamutBearing = bahamut,
            Probe = p =>
            {
                if (p.Time > UcobTrio.CastAt + 18f && p.Time < UcobGrandOctetScenario.MegaflareDiveAt)
                    nearest = PerRole.All.Select(p.Member).Min(m => MathF.Min(nearest, UcobHazards.Flat(m!.Position, Vector3.Zero)));
                if (p.Crossed(UcobTrio.CastAt + 28f)) sprinting = PerRole.All.Count(r => p.Member(r)!.HasStatus(50));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(nearest, Is.GreaterThan(19f));
        Assert.That(sprinting, Is.EqualTo(8));
    }
}
