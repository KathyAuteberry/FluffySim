using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.FruNative.DiamondDust;

namespace AnoMech.Tests;

// A guest that can play only some fights, as a web page does, and what the host may start.
public class PlayableFightTests
{
    private static readonly PeerBuildInfo Plugin = new("4.3.0.0", "AAAA"), Web = new("4.3.0", "unknown", Web: true);

    private static IScenario Of<T>(TestClient client) => client.Game.Catalog.Scenarios.Single(s => s.GetType() == typeof(T));

    private static Room RoomWith(IReadOnlyList<string>? playable, int? on420 = null)
        => new(Plugin, Web, on420, guest => guest.PlayableScenarios = playable);

    private static string? Refusal<T>(Room room) => room.Host.Multiplayer.UnplayableReason(Of<T>(room.Host));

    private static void Start<T>(Room room)
    {
        room.Host.Do(() => room.Host.Multiplayer.StartScenario(new ScenarioSelection(Of<T>(room.Host), 0, 0, 1, null)));
        room.Run(2);
    }

    private static string DiamondDust(Room room) => Of<FruDiamondDustScenario>(room.Host).FullName();

    [Test]
    public void AGuestWithoutAListCanPlayEverything()
    {
        var room = RoomWith(null);
        Assert.That(room.Host.Game.Catalog.Scenarios.Select(room.Host.Multiplayer.UnplayableReason), Is.All.Null);
    }

    [Test]
    public void TheHostStartsOnlyWhatTheGuestCanPlay()
    {
        var id = DiamondDust(RoomWith(null));
        var room = RoomWith([id]);
        Assert.That(Refusal<FruDiamondDustScenario>(room), Is.Null);
        Assert.That(Refusal<DsrStrength2Scenario>(room), Does.StartWith("Guest can't play this fight"), "seated or not");
        room.GuestTakesASeat();
        Start<DsrStrength2Scenario>(room);
        Assert.That(room.Host.Multiplayer.StartCheckFailureReason, Is.EqualTo(Refusal<DsrStrength2Scenario>(room)));
        foreach (var client in new[] { room.Host, room.Guest }) Assert.That(client.Fake.Zone.IsActive, Is.False, client.Name);
        Start<FruDiamondDustScenario>(room);
        Assert.That(room.Host.Multiplayer.StartCheckFailureReason, Is.Null);
        foreach (var client in new[] { room.Host, room.Guest }) Assert.That(client.Fake.Zone.IsActive, Is.True, client.Name);
    }

    [Test]
    public void AGuestWhoLeavesFreesTheFightAndBringsItsNewListBack()
    {
        var room = RoomWith([]);
        Assert.That(Refusal<DsrStrength2Scenario>(room), Is.Not.Null);
        // A leave right after a join is held for a while.
        room.Run(3);
        room.Guest.Do(room.Guest.Multiplayer.LeaveSession);
        room.Run(1);
        Assert.That(Refusal<DsrStrength2Scenario>(room), Is.Null);
        room.Guest.Multiplayer.PlayableScenarios = null;
        room.GuestJoins();
        Assert.That(room.Host.Multiplayer.Session.Names, Does.ContainKey(room.Guest.PeerId));
        Assert.That(Refusal<DsrStrength2Scenario>(room), Is.Null);
    }

    [Test]
    public void AHostsOwnListCountsToo()
    {
        var room = new Room(Web, Plugin, configureHost: host => host.PlayableScenarios = []);
        Assert.That(Refusal<DsrStrength2Scenario>(room), Does.StartWith("Host can't play this fight"));
    }

    [Test]
    public void ALongListIsCut()
    {
        var room = RoomWith([.. Enumerable.Range(0, NetGuard.MaxPlayableScenarios + 100).Select(i => $"fight {i}"), new string('x', 500)]);
        var kept = room.Host.Multiplayer.Session.Playable[room.Guest.PeerId];
        Assert.That(kept, Has.Count.EqualTo(NetGuard.MaxPlayableScenarios));
        room = RoomWith([new string('x', 500)]);
        Assert.That(room.Host.Multiplayer.Session.Playable[room.Guest.PeerId].Single(), Has.Length.EqualTo(NetGuard.MaxStringLength));
    }

    [Test]
    public void A420HostSkipsTheListAndA420GuestSendsNone()
    {
        var room = RoomWith([], on420: 0);
        Assert.That(room.Host.Multiplayer.Session.Names, Does.ContainKey(room.Guest.PeerId));
        Assert.That(room.Host.Multiplayer.Session.Playable, Is.Empty);
        room = RoomWith([], on420: 1);
        Assert.That(Refusal<DsrStrength2Scenario>(room), Is.Null);
    }

    // The whole list goes out with every Hello, which a relay takes up to a size.
    [Test]
    public void TheWholeCatalogueFitsAHello()
    {
        var room = new Room(Plugin, Plugin);
        room = RoomWith(room.Host.Game.Catalog.Scenarios.Select(s => s.FullName()).ToList());
        Assert.That(room.Host.Game.Catalog.Scenarios.Select(room.Host.Multiplayer.UnplayableReason), Is.All.Null);
        Assert.That(room.Host.Multiplayer.Session.Playable[room.Guest.PeerId], Has.Count.EqualTo(room.Host.Game.Catalog.Scenarios.Count));
    }
}
