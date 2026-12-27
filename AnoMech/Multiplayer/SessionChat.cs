using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Multiplayer;

public enum ChatDelivery
{
    // Ours, not confirmed by the host yet.
    Sending,
    Delivered,
    // Ours, and the host never confirmed it.
    NotDelivered,
}

public enum ChatSendResult { Sent, Empty, TooLong, TooFast, Unavailable }

// A class, not a record: a record's ToString would put the text into any log line naming it.
public sealed class ChatLine
{
    internal ChatLine(long id, Guid sender, string name, string? seat, string text, DateTimeOffset at, bool own)
        => (Id, Sender, Name, Seat, Text, At, Own) = (id, sender, name, seat, text, at, own);

    public long Id { get; }
    public Guid Sender { get; }
    // The sender's name and seat as the line came, so a line still says who wrote it after they left.
    public string Name { get; }
    public string? Seat { get; }
    public string Text { get; }
    public DateTimeOffset At { get; }
    public bool Own { get; }
    internal long? AwaitingSinceMs { get; set; }
}

// One reader's chat in one session, in memory only: the lines, whom this reader muted, and how fast
// anyone may write. Knows neither the game nor the relay; MultiplayerManager feeds it.
public sealed class SessionChat(Func<long> nowMs, Func<DateTimeOffset> now)
{
    public const int MaxLines = 100;
    // How long the host gets to confirm a line of ours.
    public const long ConfirmMs = 5000;
    // A sender's own limit. A receiver allows more, as a slow link delivers lines in a bunch.
    internal const int SendBurst = 4;
    internal const long SendIntervalMs = 1500;
    internal const int ReceiveBurst = 8;
    internal const long ReceiveIntervalMs = 1000;

    private readonly List<ChatLine> history = [];
    private readonly HashSet<Guid> muted = [];
    private readonly Dictionary<Guid, Allowance> senders = [];
    private List<ChatLine>? shown;
    private Allowance? own;
    private long lastId;
    private long readThrough;

    // Oldest first, without those of members muted here.
    public IReadOnlyList<ChatLine> Lines => shown ??= history.Where(l => !muted.Contains(l.Sender)).ToList();

    // Lines from others since MarkRead.
    public int Unread => Lines.Count(l => !l.Own && l.Id > readThrough);

    public void MarkRead() => readThrough = lastId;

    public bool IsMuted(Guid member) => muted.Contains(member);

    // For the rest of the session, this reader only. Hides the member's earlier lines too; what they
    // write while muted isn't kept.
    public void SetMuted(Guid member, bool value)
    {
        if (value ? muted.Add(member) : muted.Remove(member)) shown = null;
    }

    public ChatDelivery DeliveryOf(ChatLine line)
        => line.AwaitingSinceMs is not { } since ? ChatDelivery.Delivered
            : nowMs() - since < ConfirmMs ? ChatDelivery.Sending
            : ChatDelivery.NotDelivered;

    // Checks a line of ours and adds it; `line` is what to send when the result is Sent.
    internal ChatSendResult Write(Guid self, string name, string? seat, string? text, bool confirmed, out ChatLine? line)
    {
        line = null;
        if (ChatText.IsTooLong(text)) return ChatSendResult.TooLong;
        var clean = ChatText.Clean(text);
        if (clean.Length == 0) return ChatSendResult.Empty;
        own ??= new Allowance(SendBurst, SendIntervalMs, nowMs());
        if (!own.Take(nowMs())) return ChatSendResult.TooFast;
        line = Add(self, name, seat, clean, own: true);
        if (!confirmed) line.AwaitingSinceMs = nowMs();
        return ChatSendResult.Sent;
    }

    // Someone else's line. Null when it's empty or over their limit, and nobody should get it;
    // otherwise its cleaned text, muted here or not, for a host to pass on.
    internal string? Receive(Guid sender, string name, string? seat, string? text)
    {
        if (!senders.TryGetValue(sender, out var allowance))
            senders[sender] = allowance = new Allowance(ReceiveBurst, ReceiveIntervalMs, nowMs());
        if (!allowance.Take(nowMs())) return null;
        var clean = ChatText.Clean(text);
        if (clean.Length == 0) return null;
        if (!muted.Contains(sender)) Add(sender, name, seat, clean, own: false);
        return clean;
    }

    // The host passed our line on.
    internal void Confirm(long id)
    {
        if (history.FirstOrDefault(l => l.Own && l.Id == id) is { } line) line.AwaitingSinceMs = null;
    }

    // Ids go on, so a late confirmation can't meet a line of the next session.
    internal void Clear()
    {
        history.Clear();
        muted.Clear();
        senders.Clear();
        shown = null;
        own = null;
        readThrough = lastId;
    }

    private ChatLine Add(Guid sender, string name, string? seat, string text, bool own)
    {
        var line = new ChatLine(++lastId, sender, name, seat, text, now(), own);
        history.Add(line);
        if (history.Count > MaxLines) history.RemoveAt(0);
        shown = null;
        return line;
    }

    // `burst` lines at once, and one more every `intervalMs`.
    private sealed class Allowance(int burst, long intervalMs, long startMs)
    {
        private double left = burst;
        private long at = startMs;

        public bool Take(long nowMs)
        {
            left = Math.Min(burst, left + (nowMs - at) / (double)intervalMs);
            at = nowMs;
            if (left < 1) return false;
            left--;
            return true;
        }
    }
}
