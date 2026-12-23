#pragma warning disable CA1416
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DsrNative.Eyes;

namespace AnoMech.Tests;

public class DsrEyesTests
{
    private static IEnumerable<TestCaseData> Seats() =>
        from role in Enum.GetValues<PartyRole>()
        from difficulty in new[] { BotDifficulty.Easy, BotDifficulty.Hard }
        select new TestCaseData(role, difficulty);

    [TestCase(PartyRole.MainTank)]
    [TestCase(PartyRole.CasterDps)]
    public void PrisonCarriesStationaryHumanAndBotsBeforeRestrictingArena(PartyRole role)
    {
        FakeGame? native = null;
        var checkedPull = false;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 100, new()
        {
            PlayerRole = role, StopAt = 114.2f,
            ConfigureNative = f => native = f,
            Takeovers = [new(111f, new System.Numerics.Vector2(10, -10)),
                new(111f, new System.Numerics.Vector2(10, 10), Bot: PartyRole.OffTank)],
            Probe = p =>
            {
                if (!p.Crossed(113.9f)) return;
                Assert.That(native!.Timeline.Rows.Any(r => r["kind"] == "ac_self" && r["id"] == "0xF1"), Is.True);
                foreach (var member in p.World.Party.ActiveMembers())
                    Assert.That(System.Numerics.Vector3.Distance(member.Position, new(-11, 0, 0)), Is.LessThan(7));
                checkedPull = true;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checkedPull, Is.True);
        Assert.That(native!.BattleCharas.OccupiedSlots, Is.Zero);
        Assert.That(native.EventObjects.OccupiedSlots, Is.Zero);
    }

    [TestCaseSource(nameof(Seats))]
    public void EverySeatTradesColoursAndUsesNorthRelativeMirageSwaps(PartyRole role, BotDifficulty difficulty)
    {
        var scenario = new DsrEyesScenario();
        FakeGame? native = null;
        var checks = 0;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 100 + (int)role, new()
        {
            PlayerRole = role, BotDifficulty = difficulty, ScenarioFactory = () => scenario,
            ConfigureNative = f => { native = f; f.BattleCharas.PacketSpawnDelayFrames = 5; },
            Probe = p =>
            {
                if (p.Crossed(40.8f))
                {
                    checks++;
                    Assert.That(scenario.LastState!.Red.Order(), Is.EqualTo(new[] { PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer }.Order()));
                }
                if (p.Crossed(58.8f))
                {
                    checks++;
                    Assert.That(scenario.LastState!.Red.Order(), Is.EqualTo(new[] { PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps }.Order()));
                }
                if (p.Crossed(64.8f))
                {
                    checks++;
                    Assert.That(scenario.LastState!.HoldsRed(PartyRole.RegenHealer), Is.True);
                    Assert.That(scenario.LastState!.HoldsRed(PartyRole.ShieldHealer), Is.True);
                    var firstDps = scenario.LastState.DiveTargets[0].Min();
                    var corner = firstDps switch
                    {
                        PartyRole.MeleeDpsA => new System.Numerics.Vector3(-15, 0, -5),
                        PartyRole.MeleeDpsB => new System.Numerics.Vector3(-15, 0, 5),
                        PartyRole.PhysRangedDps => new System.Numerics.Vector3(-5, 0, 5),
                        _ => new System.Numerics.Vector3(-5, 0, -5),
                    };
                    Assert.That(System.Numerics.Vector3.Distance(p.Member(PartyRole.RegenHealer)!.Position, corner), Is.LessThan(.2f));

                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(3));
        Assert.That(native!.BattleCharas.OccupiedSlots, Is.Zero);
        Assert.That(native.EventObjects.OccupiedSlots, Is.Zero);
    }

    [TestCase(0f)] [TestCase(34f)] [TestCase(42f)] [TestCase(61f)] [TestCase(92f)] [TestCase(112.5f)] [TestCase(113.3f)] [TestCase(119f)] [TestCase(143f)] [TestCase(165f)]
    public void ReusedScenarioReleasesActorsStatusesAndTethers(float stop)
    {
        var scenario = new DsrEyesScenario();
        for (var repeat = 0; repeat < 2; repeat++)
        {
            FakeGame? native = null;
            var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, repeat, new()
            {
                ScenarioFactory = () => scenario, StopAt = stop,
                ConfigureNative = f => native = f,
            });
            Assert.That(run.Passed, run.ToString);
            Assert.That(native!.BattleCharas.OccupiedSlots, Is.Zero);
        Assert.That(native.EventObjects.OccupiedSlots, Is.Zero);
        }
    }

    [Test]
    public void BoundedRandomizedEyesClear()
    {
        for (var seed = 0; seed < 24; seed++)
        {
            var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, seed + 500, new() { PlayerRole = (PartyRole)(seed % 8) });
            Assert.That(run.Passed, run.ToString);
        }
    }

    [Test]
    public void MissingSoulBuffAndEarlyOrbContactFail()
    {
        var missing = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 0, new()
        {
            PlayerRole = PartyRole.MainTank, StopAt = 18,
            Takeovers = [new(1, new System.Numerics.Vector2(0, -15))], WriteArtifactsOnFailure = false,
        });
        Assert.That(missing.Deaths.Any(d => d.ActionId is 26821 or 26822), Is.True, missing.ToString);
        var early = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 0, new()
        {
            PlayerRole = PartyRole.MainTank, StopAt = 38,
            Takeovers = [new(33.8f, new System.Numerics.Vector2(-17, 0))], WriteArtifactsOnFailure = false,
        });
        Assert.That(early.Deaths.Any(d => d.ActionId == 26817), Is.True, early.ToString);
    }

    [TestCase(false)] [TestCase(true)]
    public void HumanTankMustResolveLbAfterFriendAppears(bool useLb)
    {
        var pressed = false;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 0, new()
        {
            PlayerRole = PartyRole.MainTank, StopAt = 122,
            Takeovers = [new(120.44f, null)], WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!useLb || !p.Crossed(121.04f)) return;
                p.World.NotifyActionResolved(p.Member(PartyRole.MainTank)!, 199, 0);
                pressed = true;
            },
        });
        Assert.That(pressed, Is.EqualTo(useLb));
        Assert.That(run.Deaths.Any(d => d.ActionId == 25314), Is.EqualTo(!useLb), run.ToString);
        if (useLb) Assert.That(run.Passed, run.ToString);
    }

    [TestCase(42f)] [TestCase(61f)] [TestCase(112.5f)] [TestCase(131f)]
    public void PauseFreezesEyesAndRescueThenBotsFinish(float at)
    {
        FakeGame native = null!;
        var paused = false;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 47, new()
        {
            ConfigureNative = f => native = f,
            Probe = p =>
            {
                if (paused || !p.Crossed(at)) return;
                paused = true;
                var time = p.Time;
                var positions = p.World.Party.AllMembers().Select(m => m.Position).ToArray();
                p.Game.Paused = true;
                for (var frame = 0; frame < 120; frame++) native.Frame(1f / 60f, p.Game.Tick);
                Assert.That(p.Time, Is.EqualTo(time));
                Assert.That(p.World.Party.AllMembers().Select(m => m.Position), Is.EqualTo(positions));
                p.Game.Paused = false;
            },
        });
        Assert.That(paused, Is.True);
        Assert.That(run.Passed, run.ToString);
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void ElementalEyesClear(int seed)
    {
        var scenario = new DsrEyesScenario();
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, seed, new() { ScenarioFactory = () => scenario });
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario.Completed, Is.True);
        Assert.That(scenario.RescueCompleted, Is.True);
        Assert.That(scenario.BlueHealingHits, Is.Zero);
        Assert.That(scenario.RedDamageHits, Is.EqualTo(16));
    }

    [TestCase(PartyRole.MainTank)] [TestCase(PartyRole.CasterDps)]
    public void BothSoulCirclesAreDrawnAroundTheirMarkedCharacters(PartyRole role)
    {
        var scenario = new DsrEyesScenario();
        var marked = new Dictionary<uint, AnoMech.Core.SimObjects.SimCharacter>();
        var checks = 0;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 100, new()
        {
            PlayerRole = role, StopAt = 18.6f, ScenarioFactory = () => scenario,
            Probe = p =>
            {
                var npcs = p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>().ToArray();
                if (p.Crossed(17.4f))
                    Assert.That(marked.Values.SelectMany(m => ((FakeBattleChara)m.Proxy!).AttachedVfx), Is.Empty);
                if (p.Crossed(12.5f))
                {
                    var friend = p.Member(scenario.LastState!.SoulMarked)!;
                    var alphinaud = npcs.Single(e => e.BNpcBaseId == DsrEyesConstants.BNpcBaseId.Alphinaud);
                    Assert.That(friend.LastLockonVfxId, Is.EqualTo(DsrEyesConstants.LockonId.SoulOfFriendship));
                    Assert.That(alphinaud.LastLockonVfxId, Is.EqualTo(DsrEyesConstants.LockonId.SoulOfDevotion));
                    marked[DsrEyesConstants.ActionId.SoulOfFriendship] = friend;
                    marked[DsrEyesConstants.ActionId.SoulOfDevotion] = alphinaud;
                }
                if (!p.Crossed(17.6f)) return;
                var circles = p.World.Party.ActiveMembers().OfType<AnoMech.Core.SimObjects.SimCharacter>().Concat(npcs)
                    .SelectMany(c => ((FakeBattleChara)c.Proxy!).AttachedVfx.Select(path => (Character: c, Path: path)));
                Assert.That(circles, Is.EquivalentTo(new[]
                {
                    (marked[DsrEyesConstants.ActionId.SoulOfFriendship], DsrEyesConstants.VfxPath.SoulOfFriendshipCircle),
                    (marked[DsrEyesConstants.ActionId.SoulOfDevotion], DsrEyesConstants.VfxPath.SoulOfDevotionCircle),
                }));
                foreach (var (ghost, action, status) in new[]
                {
                    (DsrEyesConstants.BNpcBaseId.Haurchefant, DsrEyesConstants.ActionId.SoulOfFriendship, DsrEyesConstants.StatusId.SoulOfFriendship),
                    (DsrEyesConstants.BNpcBaseId.Ysayle, DsrEyesConstants.ActionId.SoulOfDevotion, DsrEyesConstants.StatusId.SoulOfDevotion),
                })
                {
                    var caster = npcs.Single(e => e.BNpcBaseId == ghost);
                    var effect = ((FakeBattleChara)caster.Proxy!).ReceivedEffects.Single(e => e.ActionId == action);
                    Assert.That(effect.AnimationTarget, Is.EqualTo(marked[action].GameObjectId));
                    Assert.That(effect.Targets, Has.Count.EqualTo(9));
                    Assert.That(p.World.Party.ActiveMembers().All(m => m.HasStatus(status)), Is.True);
                    Assert.That(marked[DsrEyesConstants.ActionId.SoulOfDevotion].HasStatus(status), Is.True);
                    checks++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(2));
    }

    [Test]
    public void OnlyPlayersInsideTheSoulCirclesGetTheBuffs()
    {
        var checks = 0;
        ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 100, new()
        {
            PlayerRole = PartyRole.MainTank, StopAt = 18.6f,
            Takeovers = [new(16f, new System.Numerics.Vector2(0, -12))],
            Probe = p =>
            {
                if (!p.Crossed(17.6f)) return;
                foreach (var bot in Enum.GetValues<PartyRole>().Where(r => r != PartyRole.MainTank))
                    Assert.That(p.Member(bot)!.HasStatus(DsrEyesConstants.StatusId.SoulOfDevotion), Is.True, bot.ToString());
                Assert.That(p.Member(PartyRole.MainTank)!.HasStatus(DsrEyesConstants.StatusId.SoulOfDevotion), Is.False);
                checks++;
            },
        });
        Assert.That(checks, Is.EqualTo(1));
    }

    [Test]
    public void GhostsStayUntilTheirAnimationsEnd()
    {
        var checks = 0;
        ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 100, new()
        {
            StopAt = 22.2f,
            Probe = p =>
            {
                var ghosts = p.World.Children.OfType<AnoMech.Core.SimObjects.SimEnemy>()
                    .Where(e => e.BNpcBaseId is DsrEyesConstants.BNpcBaseId.Haurchefant or DsrEyesConstants.BNpcBaseId.Ysayle).ToArray();
                if (p.Crossed(20.5f)) { Assert.That(ghosts.Select(g => g.FadingOut), Is.EqualTo(new[] { false, false })); checks++; }
                if (p.Crossed(20.7f)) { Assert.That(ghosts.Select(g => g.FadingOut), Is.EqualTo(new[] { true, true })); checks++; }
                if (p.Crossed(22.1f)) { Assert.That(ghosts, Is.Empty); checks++; }
            },
        });
        Assert.That(checks, Is.EqualTo(3));
    }

    [TestCase(BotDifficulty.Easy)] [TestCase(BotDifficulty.Hard)]
    public void BothGroupsLineUpDpsTankHealerDpsFromNorthToSouth(BotDifficulty difficulty)
    {
        var checks = 0;
        var run = ScenarioRun.Execute(typeof(DsrEyesScenario), 0, 7, new()
        {
            StopAt = 27f, BotDifficulty = difficulty,
            Probe = p =>
            {
                if (!p.Crossed(26f)) return;
                checks++;
                PartyRole[] NorthToSouth(bool west) => Enum.GetValues<PartyRole>()
                    .Where(r => p.Member(r)!.Position.X < 0 == west).OrderBy(r => p.Member(r)!.Position.Z).ToArray();
                Assert.That(NorthToSouth(west: true), Is.EqualTo(new[] { PartyRole.MeleeDpsA, PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsB }));
                Assert.That(NorthToSouth(west: false), Is.EqualTo(new[] { PartyRole.CasterDps, PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.PhysRangedDps }));
            },
        });
        Assert.That(checks, Is.EqualTo(1), run.ToString);
    }
}
