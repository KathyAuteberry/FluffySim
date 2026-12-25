using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class ReviewSettingsTests
{
    private const uint Dmu = ReviewDuties.DancingMad, Fru = ReviewDuties.FuturesRewritten;

    private Configuration config = null!;
    private DateTimeOffset now;
    private Dictionary<uint, string> simulator = null!;
    private int saves;
    private ReviewSettings settings = null!;

    [SetUp]
    public void Create()
    {
        (config, now, simulator, saves) = (new(), new(2026, 12, 24, 20, 0, 0, TimeSpan.Zero), [], 0);
        settings = new(config, t => simulator.GetValueOrDefault(t), () => saves++, () => now);
    }

    private static Listing Party(uint duty, string description) => new(500, 10, duty, description);

    [Test]
    public void TheSimulatorsPickIsPassedOnApartFromTheChoice()
    {
        simulator[Dmu] = "Elemental";
        settings.Refresh();
        Assert.That(settings.At(Dmu, now), Is.EqualTo(new PartySetup(LastPicked: "Elemental")));
        settings.SetStrategy(Dmu, "Mana");
        Assert.That(settings.At(Dmu, now), Is.EqualTo(new PartySetup("Mana", LastPicked: "Elemental")));
        settings.SetStrategy(Dmu, null);
        Assert.That(settings.At(Dmu, now), Is.EqualTo(new PartySetup(LastPicked: "Elemental")));
    }

    [Test]
    public void ANameNoDutyHasIsUnknown()
    {
        config.PostmortemStrategies[Dmu] = "NA";
        simulator[Fru] = "NA";
        Assert.That(settings.Saved(Dmu), Is.Null);
        Assert.That(settings.LastPicked(Fru), Is.Null);
    }

    [Test]
    public void ARoleNumberThatDoesNotExistIsAutomatic()
    {
        config.PostmortemRole = (PartyRole)42;
        settings.Refresh();
        now = now.AddMinutes(1);
        Assert.That(settings.Role, Is.Null);
        Assert.That(settings.At(Dmu, now).Seat, Is.Null);
    }

    [Test]
    public void ADescriptionSwitchesTheSavedStrategyForItsDutyOnly()
    {
        var said = SetupChanges.Joined(settings, Party(Dmu, "ヤーン P2")).ToList();
        Assert.That(said, Has.Count.EqualTo(1));
        Assert.That(said[0], Does.Contain("Yan").And.Contain("Dancing Mad"));
        Assert.That(config.PostmortemStrategies, Is.EqualTo(new Dictionary<uint, string> { [Dmu] = "Mana" }));
        Assert.That(saves, Is.EqualTo(1));
        Assert.That(SetupChanges.Left(settings), Is.Empty);
        Assert.That(settings.Saved(Dmu), Is.EqualTo("Mana"));
    }

    [TestCase(Dmu, "P2から")]
    [TestCase(Dmu, "ヤーン")]
    [TestCase(Dmu, "ヤーン or megabin")]
    [TestCase(Fru, "リリド")]
    public void ADetectedTrineEndsWithTheNextParty(uint duty, string next)
    {
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "ヤーン 旧トライン")).Single(), Does.Contain("Yan (Mana), old Trine"));
        Assert.That(settings.At(Dmu, now).Trine, Is.EqualTo(TrineVersion.Old));
        Assert.That(settings.At(Fru, now).Trine, Is.Null);
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "旧")), Is.Empty);
        Assert.That(SetupChanges.Joined(settings, Party(duty, next)).Last(), Does.Contain("no longer assumes the old Trine"));
        Assert.That(settings.Trine, Is.Null);
        Assert.That(settings.Saved(Dmu), Is.EqualTo("Mana"));
    }

    [Test]
    public void ADetectedTrineEndsOnLeavingEvenAfterAReload()
    {
        _ = SetupChanges.Joined(settings, Party(Dmu, "旧")).ToList();
        settings = new(config, _ => null, () => saves++, () => now);
        Assert.That(settings.Trine, Is.EqualTo(TrineVersion.Old));
        Assert.That(SetupChanges.Left(settings).Single(), Does.Contain("no longer assumes the old Trine"));
        Assert.That(settings.Trine, Is.Null);
        Assert.That(SetupChanges.Left(settings), Is.Empty);
    }

    [TestCase(TrineVersion.New)]
    [TestCase(TrineVersion.Old)]
    public void ATrineChosenByHandStaysUntilAListingNamesOne(TrineVersion chosen)
    {
        settings.SetStrategy(Dmu, "Mana");
        settings.PickTrine(chosen);
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "ヤーン P2")), Is.Empty);
        Assert.That(SetupChanges.Left(settings), Is.Empty);
        Assert.That(settings.Trine, Is.EqualTo(chosen));
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "ヤーン 旧")).Count(), Is.EqualTo(chosen == TrineVersion.New ? 1 : 0));
        Assert.That(settings.Trine, Is.EqualTo(TrineVersion.Old));
    }

    [Test]
    public void OldAloneKeepsTheStrategy()
    {
        settings.SetStrategy(Dmu, "Mana");
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "旧 P2")).Single(), Does.Contain("Yan (Mana), old Trine"));
        Assert.That(settings.Saved(Dmu), Is.EqualTo("Mana"));
    }

    [Test]
    public void ADescriptionNeverSetsTheRole()
    {
        _ = SetupChanges.Joined(settings, Party(Dmu, "ヤーン D1〆")).ToList();
        Assert.That(settings.Role, Is.Null);
    }

    [Test]
    public void MegabinHasNoTrineVersion()
    {
        settings.PickTrine(TrineVersion.Old);
        settings.SetStrategy(Dmu, "Elemental");
        Assert.That(settings.Trine, Is.Null);
    }

    [Test]
    public void SaysNothingWhenNothingChanges()
    {
        settings.SetStrategy(Dmu, "Mana");
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "ヤーン")), Is.Empty);
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "P2")), Is.Empty);
        Assert.That(SetupChanges.Left(settings), Is.Empty);
        settings.PickRole(PartyRole.MainTank);
        Assert.That(SetupChanges.Called(settings, PartyRole.MainTank, 21), Is.Null);
    }

    [Test]
    public void ACalledRoleEndsWithItsPartyAndIsNeverSaved()
    {
        settings.PickRole(PartyRole.CasterDps);
        Assert.That(SetupChanges.Called(settings, PartyRole.MeleeDpsA, 34), Does.Contain("D1"));
        Assert.That(settings.Role, Is.EqualTo(PartyRole.MeleeDpsA));
        Assert.That(config.PostmortemRole, Is.EqualTo(PartyRole.CasterDps));
        Assert.That(SetupChanges.Joined(settings, Party(Dmu, "")).Single(), Does.Contain("D4"));
        Assert.That(settings.Role, Is.EqualTo(PartyRole.CasterDps));
    }

    [Test]
    public void ARolePickedByHandReplacesTheCalledOne()
    {
        settings.CallRole(PartyRole.MeleeDpsA);
        settings.PickRole(null);
        Assert.That(settings.Role, Is.Null);
    }

    [Test]
    public void WarnsWhenTheJobCannotTakeTheRole()
    {
        Assert.That(SetupChanges.Called(settings, PartyRole.MainTank, 24), Does.Contain("current job can't be MT"));
        Assert.That(SetupChanges.Called(settings, PartyRole.OffTank, 21), Does.Not.Contain("current job"));
    }

    [Test]
    public void AChangeCountsForLaterPullsOnly()
    {
        settings.SetStrategy(Dmu, "Mana");
        var first = now.AddMinutes(1);
        now = now.AddMinutes(2);
        settings.SetStrategy(Dmu, "Elemental");
        settings.CallRole(PartyRole.MeleeDpsB);
        var second = now.AddMinutes(1);
        Assert.That(settings.At(Dmu, first), Is.EqualTo(new PartySetup("Mana", null)));
        Assert.That(settings.At(Dmu, second), Is.EqualTo(new PartySetup("Elemental", PartyRole.MeleeDpsB)));
        Assert.That(settings.At(Fru, second).Strategy, Is.Null);
    }

    [Test]
    public void AnOlderPullGetsTodaysStrategyButNoRole()
    {
        now = now.AddMinutes(1);
        settings.SetStrategy(Dmu, "Mana");
        settings.CallRole(PartyRole.MeleeDpsB);
        Assert.That(settings.At(Dmu, now.AddDays(-3)), Is.EqualTo(new PartySetup("Mana", null)));
    }

    // Megabin for Dancing Mad can be reviewed without the simulator having it.
    [Test]
    public void TheSimulatorsJapaneseStrategiesCanAllBeChosen()
    {
        foreach (var scenario in AnoMech.Scenarios.ScenarioCatalog.Create().Scenarios)
            if (ReviewDuties.Of(scenario.Phase.Zone.TerritoryId) is { } duty)
                foreach (var group in scenario.AiStrats.Select(a => a.Group).Where(g => g is "Mana" or "Elemental"))
                    Assert.That(ReviewDuties.Strategy(duty.Territory, group), Is.Not.Null, $"{duty.Name}: {group}");
    }
}
