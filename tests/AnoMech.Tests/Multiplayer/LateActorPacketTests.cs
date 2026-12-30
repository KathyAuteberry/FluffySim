using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.DsrNative.Sanctity2;
using AnoMech.Scenarios.Tea.I1LimitCut;

namespace AnoMech.Tests;

// A link back after a break delivers what it missed in one go: an actor's spawn together with what
// that actor then said and did, which has to wait for its copy to load here.
public class LateActorPacketTests
{
    [Test]
    public void ABossLineWaitsForItsSpeakersCopy()
    {
        var run = Play(typeof(TeaI1LimitCutScenario), relay =>
            relay.DropAfterSending(0, carried => carried.Kind.Contains("AiReplayState"), new LinkDrops(0)));

        Assert.That(run.Relay.Outages, Is.Not.Empty);
        AssertShownAlike(run, "battle_talk");
    }

    [Test]
    public void AStatusThatRanOutDuringTheBreakIsNotShownAgain()
    {
        var run = Play(typeof(DsrSanctity2Scenario), relay =>
        {
            relay.Schedule(1, 10.80, new LinkDrops(4.514812366065947));
            relay.Schedule(0, 10.98, new LinkDrops(1.1564199995977897));
        });

        Assert.That(run.Relay.Outages, Has.Count.EqualTo(2));
        AssertShownAlike(run, "status_gain");
        AssertShownAlike(run, "status_lose");
    }

    private static MultiplayerRun Play(Type scenario, Action<TestRelay> interrupt)
    {
        var bots = typeof(IMultiplayerReplayable).IsAssignableFrom(scenario);
        var run = MultiplayerRun.Play(scenario, 0, 1, new(PartyRole.MeleeDpsA), [new(PartyRole.MainTank, bots), new(PartyRole.CasterDps, bots)],
            immortal: true, interrupt: interrupt);
        Assert.That(run.Failure, Is.Null);
        return run;
    }

    private static void AssertShownAlike(MultiplayerRun run, string kind)
    {
        var players = run.Peers.Prepend(run.Host).Select(c => c.Seat.ToString()).ToHashSet();
        foreach (var peer in run.Peers)
        {
            Assert.That(ClientParity.Rows(run.Host, players, peer.Seat).Count(r => r.Key.StartsWith(kind)), Is.Positive, $"{kind} rows to compare");
            Assert.That(ClientParity.Compare(run, peer).Where(g => g.What.StartsWith(kind)), Is.Empty, peer.Name);
        }
    }
}
