using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative;
using AnoMech.Scenarios.DsrNative.Strength1;

namespace AnoMech.Tests;

public class DsrStrength1Tests
{
    private static IEnumerable<TestCaseData> Variants() =>
        from axis in Enumerable.Range(0, 4)
        from sides in Enumerable.Range(0, 8)
        from heavy in Enumerable.Range(0, 4)
        select new TestCaseData(axis, sides, heavy);

    [TestCaseSource(nameof(Variants))]
    public void ElementalClearsAllChargeAndHeavyPatterns(int axis, int sides, int heavy)
    {
        var completed = false;
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, sides * 4 + axis, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(),
            Overrides = settings =>
            {
                var o = (DsrStrength1StateOverrides)settings;
                o.SafeAxis = axis; o.KnightSides = sides; o.HeavyCardinal = heavy;
                o.AdditionalPattern = sides;
            },
            Probe = p =>
            {
                if (p.Crossed(30.1f)) completed = ((DsrStrength1Scenario)p.Game.ActiveScenario!).Completed;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(completed, Is.True);
    }

    [Test]
    public void SeedReproducesAllRolls()
    {
        for (var seed = 0; seed < 100; ++seed)
        {
            var a = new DsrStrength1State(new Rng(seed), new());
            var b = new DsrStrength1State(new Rng(seed), new());
            Assert.That(b.KnightClocks, Is.EqualTo(a.KnightClocks));
            Assert.That((b.SafeAxis,b.KnightSides,b.HeavyCardinal,b.AdditionalPattern),
                Is.EqualTo((a.SafeAxis,a.KnightSides,a.HeavyCardinal,a.AdditionalPattern)));
        }
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void TrianglesHaveCorrectGroupsAndLightningSeparation(int axis)
    {
        var s = new DsrStrength1State(new Rng(0), new() { SafeAxis = axis });
        var points = Enumerable.Range(0, 8).Select(i => DsrStrength1Ai.Triangle(s, (PartyRole)i)).ToArray();
        for (var i = 0; i < 8; ++i)
        {
            Assert.That(points[i].Length(), Is.LessThan(21));
            Assert.That(Vector3.Dot(points[i], DsrStrength1State.Direction(s.MainGroupClock)),
                i % 2 == 0 ? Is.GreaterThan(0) : Is.LessThan(0));
            for (var j = i + 1; j < 8; ++j)
                Assert.That(Vector3.Distance(points[i],points[j]), Is.GreaterThan(5));
        }
    }

    [Test]
    public void TuuflessWaymarksPreserveProvidedCoordinates()
    {
        var marks = DsrZone.Instance.WaymarkPresets.Single().Markers;
        Assert.That(marks.Count, Is.EqualTo(8));
        Assert.That(marks[0].Offset + DsrZone.Instance.Origin, Is.EqualTo(new Vector3(100,0,87)));
        Assert.That(marks[4].Offset + DsrZone.Instance.Origin, Is.EqualTo(new Vector3(109.192f,0,90.807f)));
        Assert.That(marks[7].Offset + DsrZone.Instance.Origin, Is.EqualTo(new Vector3(90.807f,0,90.807f)));
    }

    [Test]
    public void NativeEffectTimelineMatchesFortySixCompleteRecordings()
    {
        var emitted = new Dictionary<uint, float>();
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(),
            Probe = p =>
            {
                foreach (var enemy in p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>())
                    if (enemy.Proxy is FakeBattleChara proxy)
                        foreach (var effect in proxy.ReceivedEffects)
                            emitted.TryAdd(effect.ActionId, p.World.Events.Elapsed - 3f);
            },
        });
        Assert.That(run.Passed, run.ToString);
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,
            "Scenarios/DsrNative/Strength1/RecordedTimelines.json")));
        var complete = doc.RootElement.GetProperty("sequences").EnumerateArray()
            .Where(r => r.GetProperty("effects").TryGetProperty("25562", out _) && r.GetProperty("effects").TryGetProperty("25545", out _)).ToArray();
        Assert.That(complete.Length, Is.EqualTo(46));
        foreach (var record in complete)
        foreach (var effect in record.GetProperty("effects").EnumerateObject())
        {
            var id = uint.Parse(effect.Name);
            Assert.That(emitted.ContainsKey(id), Is.True, $"missing native effect {id}");
            Assert.That(emitted[id], Is.EqualTo(effect.Value[0].GetSingle()).Within(.18f), $"native effect {id}");
        }
    }

    [TestCase(false)] [TestCase(true)]
    public void MissingMercyDodgeKillsHumanAndBot(bool bot)
    {
        var state = new DsrStrength1State(new Rng(0), new() { SafeAxis = 0 });
        var point = DsrStrength1Ai.Bait(state, PartyRole.MainTank);
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(), PlayerRole = PartyRole.MainTank,
            Overrides = o => ((DsrStrength1StateOverrides)o).SafeAxis = 0,
            Takeovers = [new(25.5f, new Vector2(point.X, point.Z), Bot: bot ? PartyRole.MainTank : null)],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == 25545), Is.True, run.ToString);
    }

    [TestCase(false)] [TestCase(true)]
    public void OverlappingLightningKillsHumanAndBot(bool bot)
    {
        var state = new DsrStrength1State(new Rng(0), new() { SafeAxis = 0 });
        var point = DsrStrength1Ai.Triangle(state, PartyRole.RegenHealer);
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(), PlayerRole = PartyRole.MainTank,
            Overrides = o => ((DsrStrength1StateOverrides)o).SafeAxis = 0,
            Takeovers = [new(19.75f, new Vector2(point.X, point.Z), Bot: bot ? PartyRole.MainTank : null)],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == 25549), Is.True, run.ToString);
    }

    [TestCase(1, 19.2f, 0f)] [TestCase(2, 21.4f, 9f)] [TestCase(3, 23.3f, 15f)]
    [TestCase(4, 25.1f, 21f)] [TestCase(5, 27f, 27f)]
    public void StandingInEachHeavyPulseFails(int pulse, float time, float radius)
    {
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(), PlayerRole = PartyRole.MainTank,
            Overrides = o => { ((DsrStrength1StateOverrides)o).HeavyCardinal = 0; ((DsrStrength1StateOverrides)o).SafeAxis = 0; },
            Takeovers = [new(time, new Vector2(0, pulse == 1 ? -12 : radius - 7))], WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == 25557 + pulse), Is.True, run.ToString);
    }

    [TestCase(0)] [TestCase(11.1f)] [TestCase(22f)] [TestCase(30.1f)]
    public void LeavingAtDifferentLifecycleStagesReleasesNativeActors(float time)
    {
        FakeGame? fake = null;
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(), StopAt = time,
            ConfigureNative = f => { fake = f; f.BattleCharas.PacketSpawnDelayFrames = 5; },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(fake!.BattleCharas.OccupiedSlots, Is.Zero);
    }

    [TestCase(12604u, 3632u, 3269u)] [TestCase(12633u, 3636u, 3268u)]
    [TestCase(12634u, 3637u, 3268u)] [TestCase(12635u, 3638u, 3268u)]
    [TestCase(12637u, 3641u, 3268u)] [TestCase(12601u, 3634u, 3268u)]
    [TestCase(12632u, 3635u, 3268u)] [TestCase(12602u, 3639u, 3268u)]
    [TestCase(12636u, 3640u, 3268u)]
    public void NativeActorsUseVisibleAuthenticatedModelsAndEquipment(uint id, uint name, uint model)
    {
        var config = DsrActors.Config(id, default);
        Assert.That(config.NameId, Is.EqualTo(name));
        Assert.That(config.ModelCharaId, Is.EqualTo(model));
        Assert.That(config.IsVisible, Is.True);
        Assert.That(config.Appearance!.BodyModel, Is.Not.Zero);
        Assert.That(config.Appearance.MainhandWeaponModel, Is.Not.Zero);
        if (id != 12604)
        {
            Assert.That(config.Appearance.HeadModel, Is.Not.Null.And.Not.Zero);
            Assert.That(config.Appearance.LegsModel, Is.Not.Null.And.Not.Zero);
        }
        if (id is 12601 or 12632) Assert.That(config.Appearance.OffhandWeaponModel, Is.Not.Null.And.Not.Zero);
    }

    [Test]
    public void CatalogExposesElementalSettingsAndKeepsFruFirst()
    {
        var scenarios = ScenarioCatalog.Create().Scenarios;
        Assert.That(scenarios[3], Is.TypeOf<AnoMech.Scenarios.FruNative.LightRampant.FruLightRampantScenario>());
        Assert.That(scenarios[4], Is.TypeOf<AnoMech.Scenarios.FruNative.UltimateRelativity.FruUltimateRelativityScenario>());
        var strength = scenarios.Single(s => s is DsrStrength1Scenario);
        Assert.That(strength.Phase.Name, Is.EqualTo("P2 King Thordan"));
        Assert.That(strength.SettingsOverrides, Is.TypeOf<DsrStrength1StateOverrides>());
    }

    [TestCase(false)] [TestCase(true)]
    public void EnteringAChargeLaneKillsHumanAndBot(bool bot)
    {
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(), PlayerRole = PartyRole.MainTank,
            Overrides = o => { ((DsrStrength1StateOverrides)o).SafeAxis = 0; ((DsrStrength1StateOverrides)o).HeavyCardinal = 0; },
            Takeovers = [new(19.2f, new Vector2(8,0), Bot: bot ? PartyRole.MainTank : null)], WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == 25556), Is.True, run.ToString);
    }

    [Test]
    public void ReusingTheScenarioAfterCancellationAndCompletionHasNoStateLeak()
    {
        var scenario = new DsrStrength1Scenario();
        foreach (var stop in new float?[] { 11.2f, null, 22f, null })
        {
            FakeGame? fake = null;
            var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 7, new()
            {
                ScenarioFactory = () => scenario, StopAt = stop, ConfigureNative = f => fake = f,
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(fake!.BattleCharas.OccupiedSlots, Is.Zero);
            Assert.That(scenario.Completed, Is.EqualTo(stop is null));
        }
    }

    [Test]
    public void KnightIdentitiesCanOccupyEveryValidPermutation()
    {
        var permutations = Enumerable.Range(0, 100).Select(seed => new DsrStrength1State(new Rng(seed),
            new() { SafeAxis = 0, KnightSides = 0, HeavyCardinal = 0, AdditionalPattern = 0 }).KnightClocks)
            .Select(clocks => string.Join(",", clocks)).Distinct().ToArray();
        Assert.That(permutations.Length, Is.EqualTo(6));
    }

    [Test]
    public void BotsReadTheArrivingKnightsBeforeMovingToTheirTriangles()
    {
        var checkedBefore = false;
        var checkedAfter = false;
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 0, new()
        {
            ScenarioFactory = () => new DsrStrength1Scenario(),
            Probe = p =>
            {
                var state = ((DsrStrength1Scenario)p.Game.ActiveScenario!).LastState!;
                if (p.Crossed(11.3f))
                {
                    checkedBefore = true;
                    Assert.That(Vector3.Distance(p.Member(PartyRole.MainTank)!.Position,
                        DsrStrength1Ai.Triangle(state, PartyRole.MainTank)), Is.GreaterThan(1));
                }
                if (p.Crossed(18f))
                {
                    checkedAfter = true;
                    for (var role = 0; role < 8; ++role)
                        Assert.That(Vector3.Distance(p.Member((PartyRole)role)!.Position,
                            DsrStrength1Ai.Triangle(state, (PartyRole)role)), Is.LessThan((PartyRole)role == p.World.Party.PlayerRole ? ScenarioRun.FrameSeconds * 6f + .001f : .05f));
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checkedBefore && checkedAfter, Is.True);
    }
}
