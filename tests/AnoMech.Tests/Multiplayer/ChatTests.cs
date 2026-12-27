using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.UwuNative.WakingTitan;

namespace AnoMech.Tests;

// Chat between whole clients through the relay, in the lobby and around a fight.
public class ChatTests
{
    private TestRelay relay = null!;
    private TestClient host = null!, ann = null!, bob = null!;

    [SetUp]
    public void Lobby()
    {
        relay = new TestRelay(1, _ => TestRelay.Perfect);
        host = new TestClient("Host", PartyRole.MainTank, 1, relay, isHost: true, slotOffset: 0, spawnFrames: (0, 0));
        ann = new TestClient("Ann", PartyRole.RegenHealer, 2, relay, isHost: false, slotOffset: 37, spawnFrames: (0, 0));
        bob = new TestClient("Bob", PartyRole.CasterDps, 3, relay, isHost: false, slotOffset: 74, spawnFrames: (0, 0));
        host.Do(() => host.Multiplayer.HostSession(TestRelay.Address));
        foreach (var peer in new[] { ann, bob }) Join(peer);
        host.Do(() => host.Multiplayer.ClaimRole(host.Seat));
        ann.Do(() => ann.Multiplayer.ClaimRole(ann.Seat));
        Run(1);
    }

    private void Join(TestClient peer) => peer.Do(() => peer.Multiplayer.JoinSession(TestRelay.Address, host.Multiplayer.SessionCode!));

    private void Run(double seconds)
    {
        for (var until = relay.Now + seconds; relay.Now < until;)
        {
            relay.AdvanceTo(relay.Now + 1 / 60.0);
            foreach (var client in new[] { host, ann, bob }) client.Frame(1 / 60f);
        }
    }

    private static ChatSendResult Say(TestClient client, string text)
    {
        var result = ChatSendResult.Unavailable;
        client.Do(() => result = client.Multiplayer.SendChat(text));
        return result;
    }

    // Past the client's own checks, as a modified client would.
    private void Forge(TestClient client, MpMessage message)
    {
        client.Do(() => typeof(MultiplayerManager).GetMethod("Transmit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
            [typeof(MpMessage)])!.Invoke(client.Multiplayer, [message]));
    }

    private static string[] Shown(TestClient client) => client.Multiplayer.Chat.Lines.Select(l => $"{l.Seat ?? "-"} {l.Name}: {l.Text}").ToArray();

    [Test]
    public void EveryoneReadsWhatAnyoneWrites()
    {
        Assert.That(Say(host, "from the host"), Is.EqualTo(ChatSendResult.Sent));
        Run(0.5);
        Assert.That(Say(ann, "from ann"), Is.EqualTo(ChatSendResult.Sent));
        Run(0.5);
        Assert.That(Say(bob, "from bob"), Is.EqualTo(ChatSendResult.Sent));
        Run(0.5);
        string[] expected = ["MT Host: from the host", "H1 Ann: from ann", "- Bob: from bob"];
        foreach (var client in new[] { host, ann, bob })
        {
            Assert.That(Shown(client), Is.EqualTo(expected), client.Name);
            Assert.That(client.Multiplayer.Chat.Lines.Select(client.Multiplayer.Chat.DeliveryOf), Is.All.EqualTo(ChatDelivery.Delivered), client.Name);
        }
        Assert.That(relay.Rejected, Is.Empty);
    }

    [Test]
    public void TheSenderIsTheRelaysNotTheMessages()
    {
        Forge(bob, new ChatMessage(ann.PeerId, "I am Ann"));
        Run(0.5);
        Assert.That(Shown(host).Concat(Shown(ann)), Is.Empty);
        Assert.That(relay.Rejected, Has.Count.EqualTo(1));
    }

    [Test]
    public void AModifiedClientIsHeldToTheLimits()
    {
        for (var i = 0; i < 500; i++) Forge(bob, new ChatMessage(bob.PeerId, $"\u0002\uE000{i} " + new string('x', 5000)));
        Say(ann, "still here");
        Run(1);
        foreach (var client in new[] { host, ann })
        {
            var flood = client.Multiplayer.Chat.Lines.Where(l => l.Sender == bob.PeerId).ToList();
            Assert.That(flood, Has.Count.InRange(1, SessionChat.ReceiveBurst + 1), client.Name);
            Assert.That(flood.Select(l => l.Text), Is.All.Length.EqualTo(ChatText.MaxLength).And.All.Matches<string>(t => char.IsAsciiDigit(t[0])));
        }
        Assert.That(relay.Sends.Count(s => s.From == 0 && s.Message is ChatMessage), Is.LessThan(20), "the host passes on no more than it takes");
    }

    [Test]
    public void AMutedMemberIsHiddenFromTheReaderAlone()
    {
        host.Multiplayer.Chat.SetMuted(bob.PeerId, true);
        Say(bob, "hello");
        Run(0.5);
        Assert.That(Shown(host), Is.Empty);
        Assert.That(Shown(ann), Is.EqualTo(new[] { "- Bob: hello" }));
        Assert.That(bob.Multiplayer.Chat.DeliveryOf(bob.Multiplayer.Chat.Lines[0]), Is.EqualTo(ChatDelivery.Delivered), "bob isn't told");
    }

    [Test]
    public void LeavingClearsTheChatAndANewcomerSeesOnlyWhatFollows()
    {
        Say(host, "before");
        Run(0.5);
        ann.Do(ann.Multiplayer.LeaveSession);
        Assert.That(Shown(ann), Is.Empty);
        Assert.That(ann.Multiplayer.ChatStatus, Is.EqualTo(ChatStatus.NoSession));
        Assert.That(Say(ann, "alone"), Is.EqualTo(ChatSendResult.Unavailable));
        Run(3);
        Join(ann);
        Run(1);
        Say(host, "after");
        Run(0.5);
        Assert.That(Shown(ann), Is.EqualTo(new[] { "MT Host: after" }));
        Assert.That(Shown(bob), Has.Length.EqualTo(2));

        host.Do(host.Multiplayer.LeaveSession);
        Run(0.5);
        Assert.That(Shown(bob), Is.Empty, "the host ended the session");
    }

    [Test]
    public void ABannedMemberIsNoLongerHeard()
    {
        host.Do(() => host.Multiplayer.BanPeer(bob.PeerId));
        Forge(bob, new ChatMessage(bob.PeerId, "still me"));
        Run(0.5);
        Assert.That(Shown(host).Concat(Shown(ann)), Is.Empty);
    }

    // The link is dead but nobody has noticed: the line goes nowhere, and says so.
    [Test]
    public void ALostLineSaysItWasNotDeliveredAndChatGoesOnAfterReconnecting()
    {
        relay.Schedule(1, relay.Now, new UploadsDie(1, 0));
        Run(0.1);
        Say(ann, "lost");
        Run(1.2);
        Assert.That(ann.Multiplayer.ChatStatus, Is.EqualTo(ChatStatus.Disconnected));
        Assert.That(Say(ann, "offline"), Is.EqualTo(ChatSendResult.Unavailable));
        Run(6);
        Assert.That(ann.Multiplayer.Chat.DeliveryOf(ann.Multiplayer.Chat.Lines[0]), Is.EqualTo(ChatDelivery.NotDelivered));
        Assert.That(Say(ann, "back"), Is.EqualTo(ChatSendResult.Sent));
        Run(0.5);
        Assert.That(Shown(bob), Is.EqualTo(new[] { "H1 Ann: back" }));
    }

    [Test]
    public void NoChatTextReachesTheLogOrTheConfiguration()
    {
        const string secret = "kupo-secret-line";
        foreach (var client in new[] { host, ann, bob }) Say(client, secret);
        Forge(bob, new ChatMessage(ann.PeerId, secret));
        relay.On420.Add(2);
        Say(host, secret);
        Run(1);
        foreach (var client in new[] { host, ann, bob })
        {
            Assert.That(client.Log.Warnings.Where(w => w.Contains(secret)), Is.Empty, client.Name);
            Assert.That(JsonSerializer.Serialize(client.Config), Does.Not.Contain(secret), client.Name);
            Assert.That(client.StreamSent.Where(s => s.Json.Contains(secret)), Is.Empty, client.Name);
        }
        Assert.That(relay.Rejected.Where(r => r.Contains(secret)), Is.Empty);
    }

    // A whole fight with everyone writing, one of the peers on 4.2.0: the fight's own messages are
    // the ones of the same fight without a word, and the 4.2.0 player misses nothing but the chat.
    [Test]
    public void ChatDuringAFightLeavesTheFightAsItIsEvenWithA420Player()
    {
        var quiet = Fight(chat: false);
        var chatty = Fight(chat: true);
        Assert.That(Stream(chatty.Host), Is.EqualTo(Stream(quiet.Host)));
        for (var i = 0; i < quiet.Peers.Count; i++)
        {
            Assert.That(Stream(chatty.Peers[i]), Is.EqualTo(Stream(quiet.Peers[i])));
            Assert.That(MultiplayerRun.Taken(chatty.Peers[i], chatty.Host).Select(m => m.Seq),
                Is.EqualTo(MultiplayerRun.Taken(quiet.Peers[i], quiet.Host).Select(m => m.Seq)));
        }
        Assert.That(chatty.HostOutcome, Is.EqualTo(quiet.HostOutcome));
        Assert.That(Shown(chatty.Host), Has.Length.EqualTo(20));
        Assert.That(Shown(chatty.Peers[0]), Has.Length.EqualTo(20));
        Assert.That(chatty.Relay.Rejected, Has.Count.EqualTo(20).And.All.Contain(nameof(ChatMessage)));
        Assert.That(quiet.Relay.Rejected, Is.Empty);
    }

    private static string[] Stream(TestClient client) => client.StreamSent.Select(s => $"{s.Message.Seq} {s.Message.GetType().Name}").ToArray();

    // Peer 2 reads as 4.2.0 does. The others write ten lines each.
    private static MultiplayerRun Fight(bool chat)
    {
        var inputs = Enumerable.Range(0, 10)
            .SelectMany(i => new[] { 0, 1 }.Select(client => (2.0 + 2 * i, client, (Action<TestClient>)(c => c.Multiplayer.SendChat($"line {i}")))));
        var run = MultiplayerRun.Play(typeof(UwuWakingTitanScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA, BotControlled: false),
            [new PlayerSeat(PartyRole.MainTank, BotControlled: false), new PlayerSeat(PartyRole.CasterDps, BotControlled: false)],
            immortal: true, interrupt: r => r.On420.Add(2), inputs: chat ? inputs : null);
        Assert.That(run.Failure, Is.Null);
        return run;
    }
}
