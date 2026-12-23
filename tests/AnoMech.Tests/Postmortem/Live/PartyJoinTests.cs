using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class PartyJoinTests
{
    private const ulong Me = 1, Leader = 10, OtherLeader = 20;
    private static readonly DateTimeOffset Start = new(2026, 12, 24, 20, 0, 0, TimeSpan.Zero);
    private static readonly Listing Opened = new(500, Leader, ReviewDuties.DancingMad, "text");
    private static readonly Listing Another = new(501, OtherLeader, ReviewDuties.DancingMad, "text");

    private PartyJoin join = null!;

    [SetUp]
    public void WatchAlone()
    {
        join = new();
        See(0, [Me]);
    }

    private PartyChange See(double at, ulong[] party, Listing? open = null) => join.Observe(Start.AddSeconds(at), Me, party, open);

    [Test]
    public void JoinsThePartyOfTheOpenListing()
    {
        Assert.That(See(1, [Me], Opened), Is.EqualTo(PartyChange.None));
        Assert.That(See(3, [Me, 11, Leader]), Is.EqualTo(PartyChange.Joined));
        Assert.That(join.Joined, Is.EqualTo(Opened));
        Assert.That(See(4, [Me, 11, Leader, 12]), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void TheRecruiterMayAppearAMomentLater()
    {
        See(1, [Me], Opened);
        Assert.That(See(2, [Me, 11]), Is.EqualTo(PartyChange.Left));
        Assert.That(See(3, [Me, 11, Leader]), Is.EqualTo(PartyChange.Joined));
    }

    [Test]
    public void AnotherPartyIsNotTheListings()
    {
        See(1, [Me], Opened);
        Assert.That(See(2, [Me, OtherLeader]), Is.EqualTo(PartyChange.Left));
        Assert.That(join.Waiting, Is.True);
        Assert.That(See(5, [Me, OtherLeader]), Is.EqualTo(PartyChange.None));
        Assert.That(See(8, [Me, OtherLeader]), Is.EqualTo(PartyChange.NotTheListings));
        Assert.That(See(9, [Me, OtherLeader]), Is.EqualTo(PartyChange.None));
        Assert.That(See(60, [Me, OtherLeader, Leader]), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void AListingSeenLongAgoDoesNotCount()
    {
        See(1, [Me], Opened);
        Assert.That(See(90, [Me, Leader]), Is.Not.EqualTo(PartyChange.Joined));
        Assert.That(join.Joined, Is.Null);
    }

    [Test]
    public void LookingAtAListingInsideAPartyDoesNotJoinIt()
    {
        See(1, [Me, 11, Leader]);
        Assert.That(See(2, [Me, 11, Leader], Opened), Is.EqualTo(PartyChange.None));
        Assert.That(See(3, [Me, 11, Leader], Opened), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void APartyFromBeforeWatchingBeganWasNotJoined()
    {
        join = new();
        Assert.That(See(1, [Me, Leader], Opened), Is.EqualTo(PartyChange.None));
        Assert.That(See(2, [Me, Leader], Opened), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void LeavesOnlyWhenThePartyStaysAway()
    {
        See(1, [Me], Opened);
        See(2, [Me, Leader]);
        Assert.That(See(3, []), Is.EqualTo(PartyChange.None));
        Assert.That(See(6, [Me, Leader]), Is.EqualTo(PartyChange.None));
        Assert.That(See(7, [Me]), Is.EqualTo(PartyChange.None));
        Assert.That(See(18, [Me]), Is.EqualTo(PartyChange.Left));
        Assert.That(join.Joined, Is.Null);
    }

    [Test]
    public void LeavingAPartyFromBeforeWatchingBeganCounts()
    {
        join = new();
        See(1, [Me, Leader]);
        See(2, [Me]);
        Assert.That(See(13, [Me]), Is.EqualTo(PartyChange.Left));
        Assert.That(See(14, [Me]), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void GoesStraightFromOnePartyToTheNext()
    {
        See(1, [Me], Opened);
        See(2, [Me, Leader]);
        See(3, [Me], Another);
        Assert.That(See(5, [Me, OtherLeader]), Is.EqualTo(PartyChange.Joined));
        Assert.That(join.Joined, Is.EqualTo(Another));
    }

    [Test]
    public void JoinsASecondPartyAMinuteAfterLeavingTheFirst()
    {
        See(1, [Me], Opened);
        Assert.That(See(2, [Me, Leader]), Is.EqualTo(PartyChange.Joined));
        See(300, []);
        Assert.That(See(311, []), Is.EqualTo(PartyChange.Left));
        See(360, [], Another);
        Assert.That(See(372, [Me, 11, OtherLeader]), Is.EqualTo(PartyChange.Joined));
        Assert.That(join.Joined, Is.EqualTo(Another));
        Assert.That(See(373, [Me, 11, OtherLeader]), Is.EqualTo(PartyChange.None));
    }

    [Test]
    public void AnUnrelatedNewPartyEndsTheOldOne()
    {
        See(1, [Me], Opened);
        See(2, [Me, Leader]);
        Assert.That(See(100, [Me, 30, 31]), Is.EqualTo(PartyChange.Left));
    }
}
