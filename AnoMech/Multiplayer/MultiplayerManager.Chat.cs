using System;
using System.Collections.Concurrent;
using System.Threading;
using AnoMech.Core.Game.Party;

namespace AnoMech.Multiplayer;

public enum ChatStatus
{
    // No session, or one still being joined.
    NoSession,
    Ready,
    // In a session, with the link to the server down.
    Disconnected,
    // The host's version doesn't pass chat on.
    HostWithoutChat,
}

// The session's chat. The relay takes a peer's messages to the host alone, so the host passes each
// line on to everyone, its writer included, whose line is confirmed by that.
public sealed partial class MultiplayerManager
{
    private SessionChat? chat;
    public SessionChat Chat => chat ??= new SessionChat(() => NowMs, () => Time.GetLocalNow());

    public ChatStatus ChatStatus =>
        IsHost ? SessionCode == null ? ChatStatus.NoSession : IsConnected ? ChatStatus.Ready : ChatStatus.Disconnected
        // The first lobby state naming us: the host knows us, and has said whether it has chat.
        : SessionCode == null || !Session.Names.ContainsKey(MyPeerId) ? ChatStatus.NoSession
        : !Session.HostHasChat ? ChatStatus.HostWithoutChat
        : IsConnected ? ChatStatus.Ready : ChatStatus.Disconnected;

    // Framework thread. The line shows up in Chat at once; Chat.DeliveryOf says how it fares.
    public ChatSendResult SendChat(string? text)
    {
        if (ChatStatus != ChatStatus.Ready) return ChatSendResult.Unavailable;
        var result = Chat.Write(MyPeerId, Session.NameOf(MyPeerId), SeatLabelOf(MyPeerId), text, confirmed: IsHost, out var line);
        if (line != null) Transmit(new ChatMessage(MyPeerId, line.Text, line.Id));
        return result;
    }

    // As the party panel shows it; null without a seat.
    public string? SeatLabelOf(Guid peerId)
        => Session.RoleOf(peerId) is { } role ? (TryResolveScenario()?.Party ?? PartyLayout.Full).Label(role) : null;

    // Chat waits in a short queue of its own: a flood of it is dropped here and can't push the
    // fight's messages out of theirs.
    private const int MaxQueuedChat = 64;
    private readonly ConcurrentQueue<(IRelayConnection Source, ChatMessage Message, bool IsFromHost, Guid Sender)> pendingChat = new();
    private int pendingChatCount;

    private void OnChatReceivedOffThread(IRelayConnection source, ChatMessage message, bool isFromHost, Guid sender)
    {
        if (Interlocked.Increment(ref pendingChatCount) > MaxQueuedChat)
        {
            Interlocked.Decrement(ref pendingChatCount);
            return;
        }
        pendingChat.Enqueue((source, message, isFromHost, sender));
    }

    private void DrainPendingChat()
    {
        while (pendingChat.TryDequeue(out var entry))
        {
            Interlocked.Decrement(ref pendingChatCount);
            // One from a session left meanwhile.
            if (!ReferenceEquals(relay, entry.Source)) continue;
            if (IsHost) PassChatOn(entry.Message, entry.Sender);
            else if (entry.IsFromHost) TakeChatFromHost(entry.Message);
        }
    }

    // The sender is the relay's, whatever PeerId says.
    private void PassChatOn(ChatMessage message, Guid sender)
    {
        if (bannedPeers.ContainsKey(sender) || !Session.Names.ContainsKey(sender)) return;
        if (Chat.Receive(sender, Session.NameOf(sender), SeatLabelOf(sender), message.Text) is { } text)
            Transmit(new ChatMessage(sender, text, message.Id));
    }

    private void TakeChatFromHost(ChatMessage message)
    {
        if (message.PeerId == MyPeerId) Chat.Confirm(message.Id);
        else if (Session.Names.ContainsKey(message.PeerId))
            Chat.Receive(message.PeerId, Session.NameOf(message.PeerId), SeatLabelOf(message.PeerId), message.Text);
    }
}
