using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.DsrNative.Sanctity2;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Tests;

public class ScenarioHumanSeatTests
{
    private static PlayerSeat[] HumanPeers => Enum.GetValues<PartyRole>()
        .Where(r => r != PartyRole.MainTank).Reverse().Select(r => new PlayerSeat(r, false)).ToArray();

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(7)]
    public void MeteorsDoesNotGiveJoiningHumansAutomaticKnockbackImmunity(int peerCount)
    {
        var peers = HumanPeers.Take(peerCount).ToArray();
        var observed = false;
        var granted = new List<PartyRole>();
        var run = MultiplayerRun.Play(typeof(DsrSanctity2Scenario), 0, 1,
            new PlayerSeat(PartyRole.MainTank, false), peers, immortal: true,
            configure: c => c.FrameObserved = client =>
            {
                if (!client.IsHost || observed || client.Game.ActiveScenario == null || client.Game.Events.Elapsed < 21.55f) return;
                observed = true;
                foreach (var role in peers.Select(p => p.Role).Append(PartyRole.MainTank))
                    if (client.Game.World.Party.Get(role) is { } member && (member.HasStatus(160) || member.HasStatus(1209))) granted.Add(role);
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(observed, Is.True);
        Assert.That(granted, Is.Empty, "human seats must press their own anti-knockback");
    }

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(7)]
    public void RelativityDoesNotTurnJoiningHumansForTheGaze(int peerCount)
    {
        var peers = HumanPeers.Take(peerCount).ToArray();
        var observed = false;
        var turned = new List<PartyRole>();
        var run = MultiplayerRun.Play(typeof(FruUltimateRelativityScenario), 0, 1,
            new PlayerSeat(PartyRole.MainTank, false), peers, immortal: true,
            configure: c => c.FrameObserved = client =>
            {
                if (!client.IsHost || observed || client.Game.ActiveScenario == null || client.Game.Events.Elapsed < 53.001f) return;
                observed = true;
                foreach (var role in peers.Select(p => p.Role))
                    if (client.Game.World.Party.Get(role) is { } member && MathF.Abs(member.Rotation) > .01f) turned.Add(role);
            });
        Assert.That(run.Failure, Is.Null);
        Assert.That(observed, Is.True);
        Assert.That(turned, Is.Empty, "the host must use each human's reported facing");
    }
}
