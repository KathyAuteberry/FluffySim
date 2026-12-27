using System.Reflection;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;

namespace AnoMech.Tests;

public class PlayerNameTests
{
    private const string Longest = "Fifteenletterss Fivee";
    private const string TooLong = "Fifteenletterss Fiveexyz";

    [TestCase(Longest, Longest)]
    [TestCase(TooLong, Longest)]
    [TestCase("  Kupo  ", "Kupo")]
    [TestCase("Kupo", "Kupo")]
    [TestCase("クポ・モーグリ", "クポ・モーグリ")]
    [TestCase("Twentyletterslongname Rest", "Twentyletterslongname")]
    [TestCase("Twentyletterslongnam Rest", "Twentyletterslongnam")]
    [TestCase("Ku\u0002\npo", "Ku po")]
    [TestCase("", "Player")]
    [TestCase(" \t ", "Player")]
    [TestCase("\u200B\u202E", "Player")]
    [TestCase(null, "Player")]
    public void ANameIsTrimmedAndCut(string? given, string expected) => Assert.That(PlayerName.Clean(given), Is.EqualTo(expected));

    [Test]
    public void ACutNeverLeavesHalfACharacter()
    {
        var before = new string('a', PlayerName.MaxLength - 1);
        Assert.That(PlayerName.Clean(before + "\U0001F600"), Is.EqualTo(before));
        Assert.That(PlayerName.Clean(before[1..] + "\U0001F600"), Is.EqualTo(before[1..] + "\U0001F600"));
    }

    [Test]
    public void OnlyNamesAreCutThatShort() => Assert.That(NetGuard.Clean(TooLong), Is.EqualTo(TooLong));

    [TestCase(false)]
    [TestCase(true)]
    public void EveryoneSeesAPlayerUnderTheSameName(bool guestSendsItUncut)
    {
        var relay = new TestRelay(1, _ => TestRelay.Perfect);
        var host = new TestClient("  " + TooLong, PartyRole.MainTank, 1, relay, isHost: true, slotOffset: 0, spawnFrames: (0, 0));
        var guest = new TestClient(TooLong, PartyRole.RegenHealer, 2, relay, isHost: false, slotOffset: 37, spawnFrames: (0, 0));
        Assert.That(guest.Multiplayer.DisplayName, Is.EqualTo(Longest));
        if (guestSendsItUncut)
            typeof(MultiplayerManager).GetField("<DisplayName>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(guest.Multiplayer, TooLong);
        host.Do(() => host.Multiplayer.HostSession(TestRelay.Address));
        guest.Do(() => guest.Multiplayer.JoinSession(TestRelay.Address, host.Multiplayer.SessionCode!));
        RunASecond();
        guest.Do(() => guest.Multiplayer.SendChat("kupo"));
        RunASecond();
        foreach (var client in new[] { host, guest })
        {
            Assert.That(client.Multiplayer.Session.NameOf(host.PeerId), Is.EqualTo(Longest));
            Assert.That(client.Multiplayer.Session.NameOf(guest.PeerId), Is.EqualTo(Longest));
            Assert.That(client.Multiplayer.Chat.Lines.Single().Name, Is.EqualTo(Longest));
        }

        void RunASecond()
        {
            for (var frame = 0; frame < 60; frame++)
            {
                relay.AdvanceTo(relay.Now + 1 / 60.0);
                foreach (var client in new[] { host, guest }) client.Frame(1 / 60f);
            }
        }
    }

    [Test]
    public void NamesFromTheHostAreCutOnArrival()
    {
        var session = new MultiplayerSession();
        var (host, guest) = (Guid.NewGuid(), Guid.NewGuid());
        var message = new MultiplayerSession { HostId = host }.ToMessage() with
        {
            Names = new Dictionary<Guid, string> { [host] = TooLong, [guest] = "  " },
        };
        session.ApplyLobbyState(message);
        Assert.That(session.NameOf(host), Is.EqualTo(Longest));
        Assert.That(session.Names[guest], Is.EqualTo("Player"));
    }
}
