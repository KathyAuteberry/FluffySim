using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;

namespace AnoMech.Tests;

// Who may play with whom: two plugins by their DLL, a web player by the release.
public class VersionCheckTests
{
    private static readonly PeerBuildInfo Plugin = new("4.3.0.0", "AAAA"), OtherDll = new("4.3.0.0", "BBBB"), NoChecksum = new("4.2.0.0", "unknown"),
        OldPlugin = new("4.2.0.0", "CCCC"), NewPlugin = new("4.4.0.0", "DDDD"),
        Web = new("4.3.0", "unknown", Web: true), OldWeb = new("4.2.0", "unknown", Web: true);

    private static IEnumerable<TestCaseData> Pairs()
    {
        yield return new(Plugin, Plugin, null);
        yield return new(Plugin, NoChecksum, null);
        yield return new(Plugin, Web, null);
        yield return new(Web, Web, null);
        yield return new(Web, OtherDll, null);
        yield return new(Plugin, OtherDll, "You and Bob have different builds of FluffySim. Everyone needs the same one.");
        yield return new(OldPlugin, Plugin, "Update FluffySim to 4.3.0 to play with Bob.");
        yield return new(Plugin, OldPlugin, "Bob has to update FluffySim to 4.3.0 to play with you.");
        yield return new(OldPlugin, Web, "Update FluffySim to 4.3.0 to play with Bob.");
        yield return new(Web, OldPlugin, "Bob has to update FluffySim to 4.3.0 to play with you.");
        yield return new(Web, NoChecksum, "Bob has to update FluffySim to 4.3.0 to play with you.");
        yield return new(OldWeb, Plugin, "Reload this page to get FluffySim 4.3.0 and play with Bob.");
        yield return new(OldWeb, Web, "Reload this page to get FluffySim 4.3.0 and play with Bob.");
        yield return new(Plugin, OldWeb, "Bob has to reload the web page to get FluffySim 4.3.0 and play with you.");
        yield return new(Plugin, new PeerBuildInfo("?", "unknown", Web: true), "You and Bob have different builds of FluffySim. Everyone needs the same one.");
        yield return new(new PeerBuildInfo("?", "unknown", Web: true), new PeerBuildInfo("?", "unknown", Web: true),
            "You and Bob have different builds of FluffySim. Everyone needs the same one.");
    }

    [TestCaseSource(nameof(Pairs))]
    public void TheOneBehindIsToldToUpdate(PeerBuildInfo mine, PeerBuildInfo theirs, string? problem)
    {
        Assert.That(mine.WhyNotWith(theirs, "Bob"), Is.EqualTo(problem));
        Assert.That(theirs.PlaysWith(mine), Is.EqualTo(problem == null));
    }

    private static IEnumerable<TestCaseData> Rooms()
    {
        yield return new(Plugin, Web, true);
        yield return new(Web, Plugin, true);
        yield return new(Plugin, OldWeb, false);
        yield return new(OldWeb, Plugin, false);
        yield return new(Web, OldPlugin, false);
        yield return new(NewPlugin, Web, false);
        yield return new(Plugin, NoChecksum, true);
        yield return new(Plugin, OtherDll, false);
    }

    [TestCaseSource(nameof(Rooms))]
    public void OnlyAGuestOfTheHostsReleaseGetsASeat(PeerBuildInfo hosts, PeerBuildInfo guests, bool seated)
    {
        var room = new Room(hosts, guests);
        Assert.That(room.Host.Multiplayer.Session.Builds[room.Guest.PeerId], Is.EqualTo(guests));
        Assert.That(room.Guest.Multiplayer.Session.Builds[room.Host.PeerId], Is.EqualTo(hosts));
        room.GuestTakesASeat();
        Assert.That(room.Host.Multiplayer.Session.RoleOf(room.Guest.PeerId), Is.EqualTo(seated ? room.Guest.Seat : null));
        Assert.That(room.Guest.Multiplayer.VersionProblem(room.Host.PeerId), seated ? Is.Null : Does.Contain("Host"));
        Assert.That(room.Host.Multiplayer.VersionProblem(room.Guest.PeerId), seated ? Is.Null : Does.Contain("Guest"));
        room.Host.Do(() => room.Host.Multiplayer.AssignRole(room.Guest.PeerId, room.Guest.Seat));
        Assert.That(room.Host.Multiplayer.Session.RoleOf(room.Guest.PeerId), Is.EqualTo(seated ? room.Guest.Seat : null), "by the host's hand");
    }

    // 4.2.0 takes a web player for a plugin without a checksum, so the web player has to stay out itself.
    [Test]
    public void AWebGuestTakesNoSeatWithA420Host()
    {
        var room = new Room(OldPlugin, Web, on420: 0);
        Assert.That(room.Host.Multiplayer.Session.Builds[room.Guest.PeerId].Web, Is.False);
        room.GuestTakesASeat();
        Assert.That(room.Host.Multiplayer.MyClaimedRole, Is.Not.Null);
        Assert.That(room.Host.Multiplayer.Session.RoleOf(room.Guest.PeerId), Is.Null);
        Assert.That(room.Guest.Multiplayer.VersionProblem(room.Host.PeerId), Is.EqualTo("Host has to update FluffySim to 4.3.0 to play with you."));
    }

    [Test]
    public void AWebHostSeatsNo420Guest()
    {
        var room = new Room(Web, OldPlugin, on420: 1);
        Assert.That(room.Guest.Multiplayer.Session.Builds[room.Host.PeerId], Is.EqualTo(Web with { Web = false }));
        room.GuestTakesASeat();
        Assert.That(room.Host.Multiplayer.Session.RoleOf(room.Guest.PeerId), Is.Null);
        Assert.That(room.Host.Multiplayer.VersionProblem(room.Guest.PeerId), Is.EqualTo("Guest has to update FluffySim to 4.3.0 to play with you."));
    }
}
