using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.FruNative.DiamondDust;

namespace AnoMech.Tests;

// The host going straight from one duty to another: a guest's way out of the first is still
// queued as the next one's Enter reaches it.
public class DutyChangeTests
{
    private static readonly PlayerSeat Host = new(PartyRole.MeleeDpsA, false);
    private static readonly PlayerSeat[] Guests = [new(PartyRole.CasterDps, false), new(PartyRole.MainTank, false)];

    // The guest's frame rate decides whether both arrive in one frame; the Enter is then taken as
    // soon as the way out is done.
    [TestCase(29, true, 0f)]
    [TestCase(21, true, 0f)]
    [TestCase(29, true, 1.5f)]
    [TestCase(60, false, 0f)]
    [TestCase(60, false, 1.5f)]
    public void AGuestToldToLeaveAndEnterAtOncePlaysTheNextDuty(int fps, bool inOneFrame, float settleSeconds)
    {
        var run = MultiplayerRun.Play(typeof(FruDiamondDustScenario), 0, 1, Host, Guests, immortal: true, nextDuty: typeof(DsrStrength2Scenario),
            peerLink: TestRelay.Perfect with { PeerFps = fps },
            configure: client => { if (!client.IsHost) client.Fake.Zone.SettleSeconds = settleSeconds; });
        Assert.That(run.Failure, Is.Null);
        foreach (var guest in run.Peers)
        {
            var end = guest.StreamTaken.Last(t => t.Message is EndMessage { ReturnedToInn: true } && t.At < run.Fights[1].EndedAt - 1).At;
            var enter = guest.StreamTaken.Last(t => t.Message is EnterMessage).At;
            var arrived = run.Relay.Delivered.Last(d => d.To == run.Peers.ToList().IndexOf(guest) + 1 && d.Carried.Message is EnterMessage).At;
            Assert.That(arrived - end < 1e-6, Is.EqualTo(inOneFrame), $"{guest.Name}: End at {end:F3}, Enter arrived at {arrived:F3}");
            Assert.That(enter - end, Is.InRange(settleSeconds, settleSeconds + 0.15), $"{guest.Name}: End at {end:F3}, Enter taken at {enter:F3}");
            Assert.That(ClientParity.Compare(run, guest), Is.Empty, guest.Name);
            Assert.That(guest.Fake.BattleCharas.Live, Is.EqualTo(run.Host.Fake.BattleCharas.Live), guest.Name);
        }
    }

    [TestCase(0f)]
    [TestCase(1.5f)]
    public void AGuestOnlyToldToLeaveGoesHome(float settleSeconds)
    {
        var run = MultiplayerRun.Play(typeof(FruDiamondDustScenario), 0, 1, Host, Guests, immortal: true,
            configure: client => { if (!client.IsHost) client.Fake.Zone.SettleSeconds = settleSeconds; },
            inputs: [(20, 0, host => host.Game.Leave())]);
        Assert.That(run.Failure, Is.Null);
        foreach (var guest in run.Peers)
        {
            Assert.That(guest.Fake.Zone.IsActive, Is.False, guest.Name);
            Assert.That(guest.Game.World.Map.IsInInstance, Is.False, guest.Name);
            Assert.That(guest.Multiplayer.MyClaimedRole, Is.EqualTo(guest.Seat), guest.Name);
        }
    }
}
