using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnoMech.Multiplayer;
using AnoMech.Network;
using static AnoMech.Tests.TestWire;

namespace AnoMech.Tests;

public class ProtocolTests
{
    // The peer types a relay passes from peers to the host; the rest are the host's alone.
    private static readonly string[] PeerTypes = ["hello", "claim", "release", "pose", "pong", "startCheckResponse", "startAbort", "entered",
        "sessionEnded", "resetRequest", "leaveRequest", "peerAppliedEnemyStatus", "peerAppliedRoleStatus", "streamGap", "streamLost", "acted",
        "peerDispelled", "peerProvokedEnemy", "peerAttackedEnemy", "chat"];

    // Host messages are only typed by RelayWire; the rest falls to deserialization.
    [Test]
    public void HostMessagesAreTypedThenDeserialized()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        Rejects(() => Receive(Bytes("{\"t\":\"ping\",\"SentAtMs\":1e999}"), true, id), "out-of-range number refused");
        Rejects(() => Receive(Bytes("{\"t\":\"ping\",\"SentAtMs\":1"), true, id), "truncated host message refused");
        Rejects(() => Receive(Bytes("{\"t\":\"notAMessage\"}"), true, id), "unknown host message type refused");
        Assert.That(Receive(Bytes("{\"t\":\"ping\",\"SentAtMs\":5}"), true, id), Is.TypeOf<PingMessage>().With.Property(nameof(PingMessage.SentAtMs)).EqualTo(5));
    }

    [Test]
    public void FullEightPlayerSnapshotIsAccepted()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var role = new RoleState(default, 0, 0, 0, 0, 0, 0, false);
        var message = new RolesSnapshotMessage(Enumerable.Repeat(role, 8).ToList());
        Assert.That(RelayWire.Validate(JsonSerializer.SerializeToUtf8Bytes<MpMessage>(message), true, id), Is.EqualTo("rolesSnapshot"));
    }

    [Test]
    public void EveryMessageFormRoundTripsAndOnlyPeerTypesPassFromPeers()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var forms = typeof(MpMessage).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToArray();
        var peerForms = 0;
        foreach (var form in forms)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(Sample<MpMessage>(form, id));
            var type = RelayWire.Validate(bytes, true, id);
            Assert.That(Receive(bytes, true, id), Is.TypeOf(form), $"{type} round-trips from the host");
            if (!PeerTypes.Contains(type))
            {
                Rejects(() => RelayWire.Validate(bytes, false, id), $"{type} refused from a peer");
                continue;
            }
            // Every Guid field is the sender's id, so a peer type names its real sender.
            Assert.That(Receive(bytes, false, id), Is.TypeOf(form), $"{type} accepted from its sender");
            Rejects(() => RelayWire.Validate(bytes, false, Guid.NewGuid()), $"{type} refused from anyone else");
            peerForms++;
        }
        Assert.That(forms, Has.Length.GreaterThan(40));
        Assert.That(peerForms, Is.EqualTo(PeerTypes.Length), "every peer type checked");
    }

    // RelayClient drops what it can't read and goes on, so a 4.2.0 player just doesn't see chat.
    // Numbered, a line it drops would leave a gap in the stream there for good.
    [Test]
    public void ChatIsRefusedBy420AndLeavesItsStreamWhole()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var chat = JsonSerializer.SerializeToUtf8Bytes<MpMessage>(new ChatMessage(id, "hi", 1));
        Rejects(() => ReceiveAs420(chat, true, id), "chat from the host");
        Rejects(() => ReceiveAs420(chat, false, id), "chat from a peer");
        Assert.That(ReceiveAs420(Bytes("{\"t\":\"ping\",\"SentAtMs\":5}"), true, id), Is.TypeOf<PingMessage>(), "what 4.2.0 knows still reads");

        var stream = new SessionStream(id, true, 1, () => 0);
        Assert.That(stream.Number(new ChatMessage(id, "hi")).Seq, Is.Zero);
        Assert.That(stream.Number(new AnnouncementMessage("next")).Seq, Is.EqualTo(1));
    }

    [Test]
    public void AHostOn420SaysNothingAboutChatAndReadsAsHavingNone()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var state = JsonSerializer.SerializeToUtf8Bytes<MpMessage>(new MultiplayerSession { HostId = id }.ToMessage());
        var session = new MultiplayerSession();
        session.ApplyLobbyState((LobbyStateMessage)Receive(state, true, id));
        Assert.That(session.HostHasChat);

        var from420 = System.Text.Encoding.UTF8.GetString(state).Replace(",\"HasChat\":true", "");
        Assert.That(from420, Does.Not.Contain("HasChat"));
        session.ApplyLobbyState((LobbyStateMessage)Receive(Bytes(from420), true, id));
        Assert.That(session.HostHasChat, Is.False);
    }

    [Test]
    public void AChatLineNamesNoTextWhenLogged()
        => Assert.That(new ChatMessage(Guid.NewGuid(), "secret").ToString(), Does.Not.Contain("secret"));

    // The longest line there can be, in characters that take the most room on the wire, against
    // what a receiver takes from a peer. The relay itself allows sixteen times that.
    [Test]
    public void TheLongestChatLineIsFarBelowThePeerLimit()
    {
        var (bytes, _) = RelayClient.Encode(new ChatMessage(Guid.NewGuid(), new string('あ', ChatText.MaxLength), long.MaxValue), compress: false);
        Assert.That(bytes, Has.Length.LessThan(RelayWire.MaxPeerMessageBytes / 40));
    }

    // A frame that sends every status list at once, each slot full: the run's start.
    [Test]
    public void LargeRealPacketFrameIsAccepted()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var slots = Enumerable.Range(0, 60).Select(i => new StatusSlotPacket((byte)i, 1, 1, 30, 1)).ToList();
        var packets = Enumerable.Range(0, 256).Select(i => (GamePacket)new StatusListPacket(0x4000FE00u + (uint)i, slots, 100, 100, 10000, 0)).ToList();
        var message = new GamePacketsMessage(packets);
        Assert.That(Receive(JsonSerializer.SerializeToUtf8Bytes<MpMessage>(message), true, id), Is.TypeOf<GamePacketsMessage>());
    }

    [Test]
    public void EveryPacketFormRoundTrips()
    {
        var id = RelayWire.PeerId(RelayWire.NewSecret());
        var forms = typeof(GamePacket).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToArray();
        var message = new GamePacketsMessage(forms.Select(form => Sample<GamePacket>(form, id)).ToList());
        var received = Receive(JsonSerializer.SerializeToUtf8Bytes<MpMessage>(message), true, id);
        Assert.That(((GamePacketsMessage)received).Packets.Select(p => p.GetType()), Is.EqualTo(forms));
    }

    private static T Sample<T>(Type type, Guid id)
    {
        var constructor = type.GetConstructors().Single();
        return (T)constructor.Invoke(constructor.GetParameters().Select(p => SampleValue(p.ParameterType, id)).ToArray());
    }

    private static object? SampleValue(Type type, Guid id)
    {
        if (type == typeof(Guid)) return id;
        if (type == typeof(string)) return "";
        if (type.IsValueType) return Activator.CreateInstance(type);
        if (type.IsArray) return Array.CreateInstance(type.GetElementType()!, 0);
        if (type.IsGenericType)
        {
            var concrete = type.IsInterface ? typeof(List<>).MakeGenericType(type.GenericTypeArguments) : type;
            return Activator.CreateInstance(concrete);
        }
        return null;
    }
}
