using AnoMech.Multiplayer;

namespace AnoMech.Tests;

public class SessionChatTests
{
    private static readonly Guid Me = Guid.NewGuid(), Ann = Guid.NewGuid(), Bob = Guid.NewGuid();
    private long now;
    private SessionChat chat = null!;

    [SetUp]
    public void NewChat()
    {
        now = 0;
        chat = new SessionChat(() => now, () => DateTimeOffset.UnixEpoch.AddMilliseconds(now));
    }

    private ChatSendResult Write(string text, bool confirmed = true) => chat.Write(Me, "Me", "MT", text, confirmed, out _);
    private string? Receive(Guid from, string? text) => chat.Receive(from, from == Ann ? "Ann" : "Bob", "H1", text);
    private string[] Texts => chat.Lines.Select(l => l.Text).ToArray();

    // ── Text ────────────────────────────────────────────────────────────────

    [TestCase("hello", "hello")]
    [TestCase("  a \t\r\n b  ", "a b")]
    [TestCase("\u0002\u0048\u0004x\u0003", "Hx", Description = "the game's payload start and end")]
    [TestCase("\uE031 MT", "MT", Description = "a game icon")]
    [TestCase("a\u202Eb\u200B\uFEFFc", "abc", Description = "direction and invisible characters")]
    [TestCase("\uD83Dx", "x", Description = "half a surrogate pair")]
    [TestCase("a\u2028b", "a b")]
    [TestCase("頭割り 散開", "頭割り 散開")]
    [TestCase("100% {0} %s <se.1> /p https://example.com", "100% {0} %s <se.1> /p https://example.com")]
    [TestCase("\u0001\uE000", "")]
    [TestCase(null, "")]
    public void TextKeepsOnlyPlainCharacters(string? text, string expected) => Assert.That(ChatText.Clean(text), Is.EqualTo(expected));

    [Test]
    public void TextIsCutToItsLengthWithoutSplittingACharacter()
    {
        Assert.That(ChatText.Clean(new string('a', 100_000)), Has.Length.EqualTo(ChatText.MaxLength));
        var cut = ChatText.Clean(new string('a', ChatText.MaxLength - 1) + "😀");
        Assert.That(cut, Is.EqualTo(new string('a', ChatText.MaxLength - 1)));
    }

    // ── Limits ──────────────────────────────────────────────────────────────

    [Test]
    public void ALineTooLongOrEmptyIsNotSent()
    {
        Assert.That(Write(new string('a', ChatText.MaxLength + 1)), Is.EqualTo(ChatSendResult.TooLong));
        Assert.That(Write(" \u0002 "), Is.EqualTo(ChatSendResult.Empty));
        Assert.That(chat.Lines, Is.Empty);
        Assert.That(Write(new string('a', ChatText.MaxLength)), Is.EqualTo(ChatSendResult.Sent));
    }

    [Test]
    public void SendingIsLimitedAndRecovers()
    {
        for (var i = 0; i < SessionChat.SendBurst; i++) Assert.That(Write($"{i}"), Is.EqualTo(ChatSendResult.Sent));
        Assert.That(Write("over"), Is.EqualTo(ChatSendResult.TooFast));
        now += SessionChat.SendIntervalMs;
        Assert.That(Write("again"), Is.EqualTo(ChatSendResult.Sent));
        Assert.That(Write("over"), Is.EqualTo(ChatSendResult.TooFast));
        Assert.That(Texts, Has.None.EqualTo("over"));
    }

    [Test]
    public void ReceivingIsLimitedForEachSenderAlone()
    {
        for (var i = 0; i < 100; i++) Receive(Ann, $"{i}");
        Assert.That(chat.Lines, Has.Count.EqualTo(SessionChat.ReceiveBurst));
        Assert.That(Receive(Ann, "over"), Is.Null);
        Assert.That(Receive(Bob, "hi"), Is.EqualTo("hi"));
    }

    // Whoever keeps to the sender's limit is never cut by a receiver's, even with ten seconds of
    // lines arriving at once.
    [Test]
    public void AnHonestSenderIsNeverCutByTheReceiver()
    {
        for (var i = 0; i < SessionChat.SendBurst; i++) Assert.That(Receive(Ann, "x"), Is.Not.Null);
        for (var t = SessionChat.SendIntervalMs; t < 10 * SessionChat.SendIntervalMs; t += SessionChat.SendIntervalMs)
        {
            now = t;
            Assert.That(Receive(Ann, "x"), Is.Not.Null);
        }
    }

    [Test]
    public void OnlyTheLastHundredLinesAreKept()
    {
        for (var i = 0; i < 150; i++, now += SessionChat.ReceiveIntervalMs) Receive(Ann, $"{i}");
        Assert.That(Texts, Is.EqualTo(Enumerable.Range(50, SessionChat.MaxLines).Select(i => $"{i}")));
    }

    // ── Muting, reading, leaving ────────────────────────────────────────────

    [Test]
    public void AMutedMembersLinesAreHiddenAndNotCountedUntilUnmuted()
    {
        Receive(Ann, "before");
        Receive(Bob, "bob");
        chat.SetMuted(Ann, true);
        Assert.That(Receive(Ann, "during"), Is.EqualTo("during"), "a host still passes it on");
        Assert.That(Texts, Is.EqualTo(new[] { "bob" }));
        Assert.That(chat.Unread, Is.EqualTo(1));
        chat.SetMuted(Ann, false);
        Receive(Ann, "after");
        Assert.That(Texts, Is.EqualTo(new[] { "before", "bob", "after" }));
    }

    [Test]
    public void OthersLinesCountAsUnreadUntilRead()
    {
        Receive(Ann, "1");
        Write("mine");
        Receive(Bob, "2");
        Assert.That(chat.Unread, Is.EqualTo(2));
        chat.MarkRead();
        Assert.That(chat.Unread, Is.Zero);
        Receive(Bob, "3");
        Assert.That(chat.Unread, Is.EqualTo(1));
    }

    [Test]
    public void ALineOfOursIsSendingUntilConfirmedOrGivenUp()
    {
        Write("first", confirmed: false);
        Write("second", confirmed: false);
        var (first, second) = (chat.Lines[0], chat.Lines[1]);
        Assert.That(chat.DeliveryOf(first), Is.EqualTo(ChatDelivery.Sending));
        chat.Confirm(first.Id);
        now += SessionChat.ConfirmMs;
        Assert.That(chat.DeliveryOf(first), Is.EqualTo(ChatDelivery.Delivered));
        Assert.That(chat.DeliveryOf(second), Is.EqualTo(ChatDelivery.NotDelivered));
        chat.Confirm(second.Id);
        Assert.That(chat.DeliveryOf(second), Is.EqualTo(ChatDelivery.Delivered), "late, but it got there");
    }

    [Test]
    public void ClearingForgetsLinesMutesAndCounts()
    {
        Receive(Ann, "1");
        chat.SetMuted(Bob, true);
        chat.Clear();
        Assert.That(chat.Lines, Is.Empty);
        Assert.That(chat.Unread, Is.Zero);
        Assert.That(chat.IsMuted(Bob), Is.False);
        Receive(Bob, "2");
        Assert.That(chat.Unread, Is.EqualTo(1));
    }
}
