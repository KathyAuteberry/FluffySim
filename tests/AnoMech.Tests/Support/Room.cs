using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;

namespace AnoMech.Tests;

// A host and one guest in a lobby, each running what the test says; on420 is the number of one that
// reads and sends as FluffySim 4.2.0 does.
internal sealed class Room
{
    private readonly TestRelay relay = new(1, _ => TestRelay.Perfect);
    public TestClient Host { get; }
    public TestClient Guest { get; }

    public Room(PeerBuildInfo host, PeerBuildInfo guest, int? on420 = null, Action<MultiplayerManager>? configureGuest = null,
        Action<MultiplayerManager>? configureHost = null)
    {
        if (on420 is { } old) relay.On420.Add(old);
        Host = new TestClient("Host", PartyRole.MainTank, 1, relay, isHost: true, slotOffset: 0, spawnFrames: (0, 0));
        Guest = new TestClient("Guest", PartyRole.RegenHealer, 2, relay, isHost: false, slotOffset: 37, spawnFrames: (0, 0));
        Host.Multiplayer.Build = host;
        Guest.Multiplayer.Build = guest;
        configureHost?.Invoke(Host.Multiplayer);
        configureGuest?.Invoke(Guest.Multiplayer);
        Host.Do(() => Host.Multiplayer.HostSession(TestRelay.Address));
        GuestJoins();
        Host.Do(() => Host.Multiplayer.ClaimRole(Host.Seat));
        Run(1);
    }

    public void GuestJoins()
    {
        Guest.Do(() => Guest.Multiplayer.JoinSession(TestRelay.Address, Host.Multiplayer.SessionCode!));
        Run(1);
    }

    public void GuestTakesASeat()
    {
        Guest.Do(() => Guest.Multiplayer.ClaimRole(Guest.Seat));
        Run(1);
    }

    public void Run(double seconds)
    {
        for (var until = relay.Now + seconds; relay.Now < until;)
        {
            relay.AdvanceTo(relay.Now + 1 / 60.0);
            foreach (var client in new[] { Host, Guest }) client.Frame(1 / 60f);
        }
    }
}
