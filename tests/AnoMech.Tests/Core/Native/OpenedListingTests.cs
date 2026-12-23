using AnoMech.Core.Native.Implementations;
using AnoMech.Postmortem;
using static FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentLookingForGroup;

namespace AnoMech.Tests.Core.Native;

public class OpenedListingTests
{
    [SetUp] public void SetUp() => FakeGame.Install();

    [TestCase(DutyCategory.HighEndDuty, 1006u, 1238u, true)]
    [TestCase(DutyCategory.HighEndDuty, 1094u, 1363u, true)]
    [TestCase(DutyCategory.HighEndDuty, 694u, 887u, false)]
    public void AListingNamesItsDutyAndOnlyReviewedOnesAreFollowed(DutyCategory category, uint duty, uint territory, bool followed)
    {
        Assert.That(OpenedListing.Territory(category, duty), Is.EqualTo(territory));
        Assert.That(Analyzer.Follows(territory), Is.EqualTo(followed));
    }

    [TestCase(DutyCategory.None, 0u)]
    [TestCase(DutyCategory.HighEndDuty, 0u)]
    [TestCase(DutyCategory.Roulette, 1094u)]
    [TestCase(DutyCategory.TheHunt, 1006u)]
    public void AListingForNoParticularDutyHasNone(DutyCategory category, uint duty) => Assert.That(OpenedListing.Territory(category, duty), Is.Null);
}
