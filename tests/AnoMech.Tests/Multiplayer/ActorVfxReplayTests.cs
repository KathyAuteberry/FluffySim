using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.DmuNative.ForsakenNull;
using AnoMech.Scenarios.DsrNative.Eyes;
using AnoMech.Scenarios.DsrNative.Sanctity1;
using AnoMech.Scenarios.DsrNative.Sanctity2;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.FruNative.Apocalypse;
using AnoMech.Scenarios.FruNative.Darklit;
using AnoMech.Scenarios.FruNative.DiamondDust;
using AnoMech.Scenarios.FruNative.LightRampant;

namespace AnoMech.Tests;

// The effects the sim attaches to a character itself (SimCharacter.AddVfx), head markers mostly:
// every guest shows each of the host's once, and loses it when the host does.
public class ActorVfxReplayTests
{
    private const uint Lockon = 161;
    private const string LockonPath = "vfx/lockon/eff/161.avfx";
    private const string PlainPath = "vfx/monster/c0501/eff/c0501_hide_sp07_t0x.avfx";

    [TestCase(typeof(FruDiamondDustScenario))]
    [TestCase(typeof(FruLightRampantScenario))]
    [TestCase(typeof(FruApocalypseScenario))]
    [TestCase(typeof(FruDarklitScenario))]
    [TestCase(typeof(DsrEyesScenario))]
    [TestCase(typeof(DsrStrength2Scenario))]
    [TestCase(typeof(DsrSanctity1Scenario))]
    [TestCase(typeof(DsrSanctity2Scenario))]
    [TestCase(typeof(DmuForsakenNullScenario))]
    public void EverySeatShowsTheHostsAttachedEffectsOnce(Type scenarioType)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != PartyRole.MeleeDpsA).Select(r => new PlayerSeat(r, false)).ToArray();
        var run = MultiplayerRun.Play(scenarioType, 0, 3, new PlayerSeat(PartyRole.MeleeDpsA, false), peers, immortal: true);
        Assert.That(run.Failure, Is.Null);
        var host = Effects(run.Host);
        Assert.That(host, Is.Not.Empty, "the host attached nothing");
        foreach (var peer in run.Peers) Assert.That(Effects(peer), Is.EquivalentTo(host), peer.Seat.ToString());
    }

    private static List<string> Effects(TestClient client) => client.Fake.Timeline.Rows
        .Where(r => r["kind"] is "attach_vfx" or "remove_vfx")
        .Select(r => $"{r["kind"]} {r["id"]} on {client.NameAt(Convert.ToUInt32(r["actor"], 16), double.Parse(r["t"], System.Globalization.CultureInfo.InvariantCulture))}")
        .ToList();

    // 4.2.0 plays the plain head marker, which runs its full length whatever the host does.
    [TestCase(typeof(DmuForsakenNullScenario))]
    [TestCase(typeof(FruApocalypseScenario))]
    [TestCase(typeof(DsrEyesScenario))]
    public void AGuestOn420ShowsEachLockonAsAHeadMarkerAndNothingElseChanges(Type scenarioType)
    {
        var run = MultiplayerRun.Play(scenarioType, 0, 3, new PlayerSeat(PartyRole.MeleeDpsA, false), [new PlayerSeat(PartyRole.CasterDps, false)],
            immortal: true, interrupt: r => r.On420.Add(1));
        Assert.That(run.Failure, Is.Null);
        var host = Effects(run.Host).Where(e => e.StartsWith("attach_vfx vfx/lockon/")).ToList();
        var peer = run.Peers[0];
        Assert.That(Effects(peer), Is.Empty);
        Assert.That(HeadMarkers(peer), Is.EqualTo(HeadMarkers(run.Host) + host.Count));
    }

    private static int HeadMarkers(TestClient client) => client.Fake.Timeline.Rows.Count(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22");

    [Test]
    public void ALockonGoesOutAsTheHeadMarkerEveryBuildKnows()
    {
        var packets = Record(chara =>
        {
            Natives.Vfx.LockonIconName(Lockon);
            chara.AttachVfx(LockonPath);
        });
        var json = JsonDocument.Parse(JsonSerializer.Serialize<GamePacket>(packets.Single())).RootElement;
        Assert.That(json.GetProperty("k").GetString(), Is.EqualTo("control"));
        Assert.That(json.GetProperty("Category").GetUInt32(), Is.EqualTo(0x22));
        Assert.That(json.GetProperty("Args")[0].GetUInt32(), Is.EqualTo(Lockon));
        Assert.That(json.GetProperty("ArgIndex").GetInt32(), Is.EqualTo(1));
        Assert.That(json.GetProperty("ArgActor").GetUInt32(), Is.EqualTo(json.GetProperty("Actor").GetUInt32()));
    }

    [Test]
    public void OtherPacketsLookAsTheyDidToOlderBuilds()
    {
        Assert.That(JsonSerializer.Serialize<GamePacket>(new RemoveStaticVfxPacket(4)), Is.EqualTo("""{"k":"removeStaticVfx","Id":4}"""));
        Assert.That(JsonSerializer.Serialize<GamePacket>(new ControlPacket(1, 0x22, [1])), Does.Not.Contain("Vfx"));
        Assert.That(JsonSerializer.Serialize<GamePacket>(new SpawnStaticVfxPacket(1, "p", 0, 0, 0, 0, 1, 1, 1)), Does.Not.Contain("\"Actor\""));
    }

    [Test]
    public void AHeadMarkerFromAnOlderHostStillPlays()
        => WithReplay((fake, replay, _) =>
        {
            replay.Apply(new ControlPacket(PacketActor.Self, 0x22, [Lockon, 0, 0, 0, 0, 0, 0, 0], 1, PacketActor.Self));
            Assert.That(Kinds(fake), Is.EqualTo(new[] { "ac_self" }));
        });

    [TestCase(5.1, true)]
    [TestCase(5.5, true)]
    [TestCase(7.0, false)]
    public void TheHostsRemovalIsFollowedUnlessTheEffectMayHaveFreedItself(double age, bool removed)
        => WithReplay((fake, replay, clock) =>
        {
            replay.Apply(Marker(1));
            clock.Seconds = age;
            replay.Apply(new RemoveStaticVfxPacket(1, PacketActor.Self, 5.09f));
            replay.Apply(new RemoveStaticVfxPacket(1, PacketActor.Self, 5.09f));
            Assert.That(Kinds(fake), Is.EqualTo(removed ? new[] { "attach_vfx", "remove_vfx" } : new[] { "attach_vfx" }));
        });

    [Test]
    public void TheRunsEndNeverRemovesAnEffectThatPlaysOutByItself()
        => WithReplay((fake, replay, _) =>
        {
            replay.Apply(Marker(1));
            replay.Clear();
            replay.Apply(new RemoveStaticVfxPacket(1, PacketActor.Self, 5.09f));
            Assert.That(Kinds(fake), Is.EqualTo(new[] { "attach_vfx" }));
        });

    [TestCase(PlainPath, true)]
    [TestCase("vfx/../../anything.avfx", false)]
    [TestCase("bgcommon/anything.avfx", false)]
    [TestCase("vfx/monster/anything.tex", false)]
    public void OnlyEffectFilesAreAttached(string path, bool attached)
        => WithReplay((fake, replay, _) =>
        {
            replay.Apply(new SpawnStaticVfxPacket(1, path, 0, 0, 0, 0, 1, 1, 1, PacketActor.Self));
            Assert.That(Kinds(fake), Is.EqualTo(attached ? new[] { "attach_vfx" } : Array.Empty<string>()));
            Assert.That(fake.Vfx.StaticSpawns, Is.Empty);
        });

    // FluffySim Web shows its own recorder's packets, whether it plays alone, hosts (another
    // recorder over it) or is a guest (the replay over it).
    [Test]
    public void ARecorderUnderAHostOrAGuestHearsAMarkerOnce()
    {
        FakeGame.Install();
        var page = PacketRecorder.Install();
        page.Recording = true;
        try
        {
            var sent = Record(chara =>
            {
                Natives.Vfx.LockonIconName(Lockon);
                chara.AttachVfx(LockonPath)!.Remove();
            }, install: false);
            Assert.That(Markers(page.Drain()), Is.EqualTo(new[] { "0x22", "remove" }), "under the host");
            Assert.That(Markers(sent), Is.EqualTo(new[] { "0x22", "remove" }), "the host");

            using var world = new SimWorld(new EventScheduler());
            var natives = PeerNatives.Install();
            try
            {
                var replay = new PacketReplay(natives, world, PartyRole.CasterDps);
                replay.Apply(Npc);
                foreach (var packet in sent)
                    replay.Apply(packet switch
                    {
                        ControlPacket c => c with { Actor = Npc.Actor, ArgActor = Npc.Actor },
                        RemoveStaticVfxPacket r => r with { Actor = Npc.Actor },
                        _ => packet,
                    });
                Assert.That(Markers(page.Drain()), Is.EqualTo(new[] { "0x22", "remove" }), "under the guest");
            }
            finally { natives.Uninstall(); }
        }
        finally { page.Uninstall(); }
    }

    private static readonly SpawnNpcPacket Npc = new(0x4000_1234, 9020, 0, 100, true, EnemyListMode.Never, SpawnVisibility.Visible,
        0, null, null, false, 0, true, 0, 0, 0, 0, 0, 0, null, null, 0);

    private static string[] Markers(IEnumerable<GamePacket> packets) => packets.Select(p => p switch
    {
        ControlPacket { Category: 0x22, Vfx: not 0 } => "0x22",
        RemoveStaticVfxPacket => "remove",
        _ => "",
    }).Where(m => m != "").ToArray();

    private static ControlPacket Marker(uint id) => new(PacketActor.Self, 0x22, [Lockon, 0, 0, 0, 0, 0, 0, 0], 1, PacketActor.Self, Vfx: id);

    private static string[] Kinds(FakeGame fake) => fake.Timeline.Rows.Select(r => r["kind"]).Where(k => k is "attach_vfx" or "remove_vfx" or "ac_self").ToArray();

    private static List<GamePacket> Record(Action<IBattleCharaProxy> show, bool install = true)
    {
        if (install) FakeGame.Install();
        var recorder = PacketRecorder.Install();
        recorder.Recording = true;
        try
        {
            var config = new EnemySpawnConfig(9020, 0, 100, true, EnemyListMode.Never, SpawnVisibility.Visible, new Placement(Vector3.Zero, 0f));
            var chara = Natives.BattleCharas.SpawnBattleNpcFromPacket(config, new Placement(Vector3.Zero, 0f), out _)!;
            recorder.Drain();
            show(chara);
            return recorder.Drain();
        }
        finally { recorder.Uninstall(); }
    }

    private sealed class Clock : TimeProvider
    {
        public double Seconds;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => (long)(Seconds * 1000);
    }

    private static void WithReplay(Action<FakeGame, PacketReplay, Clock> test)
    {
        var fake = FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var natives = PeerNatives.Install();
        var clock = new Clock();
        try { test(fake, new PacketReplay(natives, world, PartyRole.CasterDps, clock), clock); }
        finally { natives.Uninstall(); }
    }
}
