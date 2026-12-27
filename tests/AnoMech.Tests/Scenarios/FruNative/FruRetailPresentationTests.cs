#pragma warning disable CA1416
using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative;
using AnoMech.Scenarios.FruNative.Apocalypse;
using AnoMech.Scenarios.FruNative.CrystallizeTime;
using AnoMech.Scenarios.FruNative.Darklit;
using AnoMech.Scenarios.FruNative.DiamondDust;
using AnoMech.Scenarios.FruNative.LightRampant;
using AnoMech.Scenarios.FruNative.MirrorMirror;
using AnoMech.Scenarios.FruNative.Pandora;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Tests;

public class FruRetailPresentationTests
{
    [Test]
    public void EveryHammerPuddleIsToldToFadeWhenItStopsHurting()
    {
        var rows = Run(typeof(FruLightRampantScenario));
        var shown = rows.Where(r => r["kind"] == "eobj_spawn" && r["id"] == FruConstants.PuddleEObjId.ToString()).Select(At).ToArray();
        var faded = rows.Where(r => r["kind"] == "ac" && r["id"] == "0x6A" && r["actor_name"] == $"EObj{FruConstants.PuddleEObjId}").Select(At).ToArray();
        Assert.That(shown, Has.Length.EqualTo(10));
        Assert.That(faded, Is.EqualTo(shown.Select(t => t + FruLightRampantRules.PuddleLifetime)).Within(.05f));
    }

    [Test]
    public void LightRampantBossStaysAttackableUntilSheVanishes()
    {
        var seen = new List<bool>();
        Run(typeof(FruLightRampantScenario), probe: p =>
        {
            var boss = p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == FruConstants.BNpcBaseId.UsurperOfFrost);
            if (p.Crossed(11f) || p.Crossed(11.2f) || p.Crossed(40.2f)) seen.Add((boss!.Proxy!.TargetableStatus & 2) != 0);
        });
        Assert.That(seen, Is.EqualTo(new[] { true, false, true }));
    }

    [TestCase(0)] [TestCase(1)]
    public void ApocalypseBossWaitsWhereSheLandedThenTeleportsBack(int strat)
    {
        Vector3? landed = null;
        var returned = false;
        Run(typeof(FruApocalypseScenario), strat, p =>
        {
            var scenario = (FruApocalypseScenario)p.Game.ActiveScenario!;
            if (p.Crossed(26f)) landed = scenario.BossPosition;
            if (p.Crossed(28f)) Assert.That(scenario.BossPosition, Is.EqualTo(landed));
            if (!p.Crossed(28.2f)) return;
            Assert.That(scenario.BossPosition, Is.EqualTo(Vector3.Zero));
            returned = true;
        }, o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.SpiritTarget = PartyRole.CasterDps; });
        Assert.That(returned, Is.True);
        Assert.That(landed!.Value.Length(), Is.GreaterThan(1f));
    }

    [Test]
    public void ThinIceShowsNoCountdownAndGoesWithTheIce()
    {
        var checks = 0;
        Run(typeof(FruDiamondDustScenario), probe: p =>
        {
            foreach (var member in p.World.Party.ActiveMembers())
            {
                if (p.Crossed(50f)) { Assert.That(member.FindStatus(911)!.RemainingTime, Is.Zero); checks++; }
                if (p.Crossed(54f)) { Assert.That(member.HasStatus(911), Is.False); checks++; }
            }
        });
        Assert.That(checks, Is.EqualTo(16));
    }

    [TestCase(0, false)] [TestCase(0, true)] [TestCase(1, false)] [TestCase(1, true)]
    public void MirrorPairStacksCanFallOnEitherRole(int strat, bool dps)
    {
        // Partners share a spot, and a stack only tells where it fell: move its targets off it.
        var offset = new Vector3(0, 0, .5f);
        var expected = Array.Empty<Vector3>();
        var rows = Run(typeof(FruMirrorMirrorScenario), strat, p =>
        {
            if (!p.Crossed(34.2f)) return;
            var targets = p.World.Party.ActiveMembers().Where(m => ((ISimPartyMember)m).Role.IsDps() == dps).ToArray();
            foreach (var member in targets) member.SetPosition(new Placement(member.Position + offset, member.Rotation));
            expected = targets.Select(m => m.Position).ToArray();
        }, o =>
        {
            var x = (FruMirrorMirrorStateOverrides)o;
            x.Pairs = true;
            x.PairTargetsDps = dps;
        });
        // The packet is in world coordinates, centred on 100, 100.
        var struck = rows.Where(r => r["kind"] == "ability" && r["id"] == "40222")
            .Select(r => r["ae_pos"].Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray())
            .Select(v => new Vector2(v[0] - 100, v[2] - 100)).ToArray();
        Assert.That(struck, Has.Length.EqualTo(4));
        foreach (var position in struck)
            Assert.That(expected.Min(e => Vector2.Distance(new(e.X, e.Z), position)), Is.LessThan(.1f), $"{position} in {string.Join(" ", expected)}");
    }

    [Test]
    public void DarkFireAndTheFirstLaserLeaveFireResistanceDown()
    {
        var holders = new HashSet<PartyRole>();
        Run(typeof(FruUltimateRelativityScenario), probe: p =>
        {
            foreach (var member in p.World.Party.ActiveMembers().Where(m => m.HasStatus(FruConstants.StatusId.FireResistanceDownII)))
                holders.Add(((ISimPartyMember)member).Role);
        });
        Assert.That(holders, Has.Count.EqualTo(8));
    }

    [TestCase(0)] [TestCase(1)]
    public void DarklitGoesOnUntilEdgeOfOblivionHasHit(int strat)
    {
        var cones = Array.Empty<float>();
        var vulnerable = false;
        var fragmentShown = false;
        var rows = Run(typeof(FruDarklitScenario), strat, p =>
        {
            var scenario = (FruDarklitScenario)p.Game.ActiveScenario!;
            if (p.Crossed(20f))
            {
                cones = p.World.Party.ActiveMembers().Where(m => scenario.PathTargets.Contains(((ISimPartyMember)m).Role))
                    .Select(m => m.FindStatus(2257)!.RemainingTime).ToArray();
                var fragment = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == FruConstants.BNpcBaseId.FragmentOfFate);
                fragmentShown = fragment.HasStatus(2398) && fragment.SpawnConfig is { IsHostile: false, EnemyList: EnemyListMode.Never };
            }
            if (p.Crossed(31.2f)) vulnerable = p.World.Party.Get(scenario.SomberTargets[0])!.HasStatus(FruConstants.StatusId.PhysicalVulnerabilityUp);
        });
        Assert.That(cones, Has.Length.EqualTo(4).And.All.LessThan(12f));
        Assert.That(vulnerable && fragmentShown, Is.True);
        Assert.That(Lines(rows).Select(l => l.Line), Is.EqualTo(new uint[] { 0x07, 0x08, 0x09 }));
        Assert.That(EdgeHits(rows), Has.Length.EqualTo(1));
        Assert.That(EdgeHits(rows)[0], Is.EqualTo(36.45f).Within(.2f));
    }

    [Test]
    public void CrystallizeTimeEndsUnderASecondEdgeOfOblivion()
        => Assert.That(EdgeHits(Run(typeof(FruCrystallizeTimeScenario))), Is.EqualTo(new[] { 17f, 76.1f }).Within(.25f));

    [TestCase(false)] [TestCase(true)]
    public void TheFullPhaseSpeaksEachLineOnceAndSwingsThroughout(bool enrage)
    {
        var rows = Run(typeof(FruPandoraSequenceScenario),
            overrides: o => ((FruPandoraSequenceOverrides)o).ResolveTerminalEnrage = enrage, mayDie: enrage);
        var lines = new uint[] { 0x23, 0x27, 0x28, 0x29, 0x2A, 0x22, 0x26, 0x2B, 0x2C, 0x25, 0x2D, 0x2E, 0x2F, 0x30 };
        Assert.That(Lines(rows).Select(l => l.Line), Is.EqualTo(enrage ? [.. lines, 0x31, 0x32, 0x33] : lines));
        Assert.That(Effects(rows, 40114), Has.Length.EqualTo(25));
        Assert.That(Effects(rows, 40115), Has.Length.EqualTo(50));
    }

    private static float[] EdgeHits(IReadOnlyList<Dictionary<string, string>> rows)
        => Effects(rows, 40174).GroupBy(t => MathF.Round(t)).Select(g => g.First()).ToArray();

    private static float[] Effects(IReadOnlyList<Dictionary<string, string>> rows, uint action)
        => rows.Where(r => r["kind"] == "ability" && r["id"] == action.ToString()).Select(At).ToArray();

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static (uint Line, float Time)[] Lines(IReadOnlyList<Dictionary<string, string>> rows)
        => rows.Where(r => r["kind"] == "director" && r["id"] == "0x80000027")
            .Select(r => (Convert.ToUInt32(r["p"].Split(',')[1], 16), At(r))).ToArray();

    private static IReadOnlyList<Dictionary<string, string>> Run(Type scenario, int strat = 0, Action<ScenarioProbe>? probe = null,
        Action<object>? overrides = null, bool mayDie = false)
    {
        FakeGame? native = null;
        var run = ScenarioRun.Execute(scenario, strat, 3, new()
        {
            ConfigureNative = n => native = n,
            Overrides = overrides,
            Probe = probe,
            WriteArtifactsOnFailure = false,
        });
        if (!mayDie) Assert.That(run.Passed, run.ToString);
        return native!.Timeline.Rows;
    }
}
