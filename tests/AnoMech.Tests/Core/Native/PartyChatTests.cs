using System.Text;
using AnoMech.Core.Native.Implementations;

namespace AnoMech.Tests.Core.Native;

public class PartyChatTests
{
    [Test]
    public void AlwaysAddressesThePartyInOneLineWithoutPlaceholders()
        => Assert.That(PartyChat.Line("/shout  hi\n<t> there"), Is.EqualTo("/p /shout hi t there"));

    [Test]
    public void NothingToSayIsNotSent() => Assert.That(PartyChat.Line(" \n "), Is.Null);

    [TestCase("word ")]
    [TestCase("絶妖星乱舞")]
    [TestCase("🎵")]
    public void LongLinesAreCutToWhatTheGameAccepts(string unit)
    {
        var line = PartyChat.Line(string.Concat(Enumerable.Repeat(unit, 300)))!;
        Assert.That(Encoding.UTF8.GetByteCount(line), Is.InRange(400, 500));
        Assert.That(line, Does.StartWith("/p ").And.EndsWith("…"));
        Assert.That(line, Does.Not.Contain("\uFFFD"));
    }
}
