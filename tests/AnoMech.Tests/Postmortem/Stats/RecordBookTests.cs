using AnoMech.Postmortem;
using AnoMech.Postmortem.Stats;

namespace AnoMech.Tests.Postmortem.Stats;

public class RecordBookTests
{
    private const uint Duty = 1363;
    private static readonly DateTimeOffset Day = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private RecordBook book = null!;

    [SetUp]
    public void SetUp()
    {
        book = new();
        book.IAm(new(1, "My Self", "Atomos"));
    }

    private static Seat Me => new(1, "My Self", "Atomos");
    private static Seat Alex => new(2, "Alex Example", "Tonberry");
    private static Seat Blair => new(3, "Blair Sample", "Tonberry");

    private static PullFacts Pull(int minute, uint[]? fault = null, Seat[]? party = null, bool certain = true, PullEnd end = PullEnd.Wipe, bool counts = true, uint recorder = 1, string mechanic = "Towers")
        => new(Day.AddMinutes(minute), Duty, 60, end, counts, fault == null ? "" : mechanic, certain, party ?? [Me, Alex, Blair], fault ?? [], recorder);

    private static Dictionary<uint, Identity> Live(params (uint Entity, ulong Content, string Name, string World)[] who)
        => who.ToDictionary(w => w.Entity, w => new Identity(w.Content, w.Name, w.World));

    private PersonStats Stats(string name) => PersonStats.Of(book, book.Find(name).Single());

    [Test]
    public void AWipeCountsAgainstWhoCausedItAndIsSharedWhenSeveralDid()
    {
        book.Take(Pull(0, [2]), "1");
        book.Take(Pull(5, [2, 3], certain: false), "1");
        book.Take(Pull(10), "1");
        book.Take(Pull(15, end: PullEnd.Clear), "1");

        var total = Stats("Alex Example").Total;
        Assert.That((total.Pulls, total.Wipes, total.Clears, total.Alone, total.Shared, total.Certain, total.Likely), Is.EqualTo((4, 3, 1, 1, 1, 1, 1)));
        Assert.That(total.Mechanics.Single(), Is.EqualTo(new MechanicCount("Towers", 2, Day.AddMinutes(5))));
        Assert.That(Stats("Blair Sample").Total.Shared, Is.EqualTo(1));
    }

    [Test]
    public void ReadingAPullAgainUpdatesItInsteadOfCountingItTwice()
    {
        Assert.That(book.Take(Pull(0, [2]), "1"), Is.EqualTo(Taken.Added));
        var again = Pull(0, [3]);
        Assert.That(book.Take(again with { Start = again.Start.AddSeconds(1) }, "2"), Is.EqualTo(Taken.Updated));

        Assert.That(book.Pulls, Has.Count.EqualTo(1));
        Assert.That(book.Pulls[0].JudgedBy, Is.EqualTo("2"));
        Assert.That(Stats("Alex Example").Total.BlamedFor, Is.Zero);
        Assert.That(Stats("Blair Sample").Total.BlamedFor, Is.EqualTo(1));
    }

    [Test]
    public void ACorrectionOutlivesANewVerdict()
    {
        book.Take(Pull(0, [2]), "1");
        var alex = book.Find("Alex Example").Single().Id;
        book.Correct(Day, Duty, []);
        book.Take(Pull(0, [2]), "2");
        Assert.That(Stats("Alex Example").Total.BlamedFor, Is.Zero);

        book.Correct(Day, Duty, [alex]);
        Assert.That(Stats("Alex Example").Total.Corrected, Is.EqualTo(1));
        book.Correct(Day, Duty, null);
        Assert.That(Stats("Alex Example").Total.Certain, Is.EqualTo(1));
    }

    [Test]
    public void ReadingALogAgainAddsTheJobsAndTheyFollowThePerson()
    {
        var detail = new PullDetail("Alex Example's arrow hit Blair Sample.", "", "", "", "", [], [], [], []);
        book.Take(Pull(0, [2]) with { Detail = detail }, "1");
        Assert.That(book.Pulls[0].Jobs, Is.Empty);
        book.Take(Pull(0, [2], [Me, Alex with { Job = 41 }, Blair with { Job = 40 }]) with { Detail = detail }, "2");
        book.Take(Pull(0, [2]) with { Detail = detail }, "3");
        var pull = book.Pulls[0];
        string Told() => pull.Detail!.WithNames(id => book.Get(id)?.Name ?? "someone", id => $" ({pull.Jobs.GetValueOrDefault(id)})").Headline;
        Assert.That(Told(), Is.EqualTo("Alex Example (41)'s arrow hit Blair Sample (40)."));

        // The client's word merges the person known only from logs into the one it knows.
        book.Take(Pull(5, party: [Me, new(9, "Old Name", "Tonberry")]), "3", Live((1, 1, "My Self", "Atomos"), (9, 7, "Old Name", "Tonberry")));
        book.Take(Pull(10, party: [Me, Alex]), "3", Live((1, 1, "My Self", "Atomos"), (2, 7, "Alex Example", "Tonberry")));
        Assert.That(Told(), Is.EqualTo("Alex Example (41)'s arrow hit Blair Sample (40)."));
        Assert.That(pull.Jobs.Keys, Is.SubsetOf(pull.Party));

        book.Forget(book.Find("Blair Sample").Single().Id);
        Assert.That(pull.Jobs.Values, Is.EqualTo(new[] { 41u }));
    }

    [Test]
    public void AnotherLogThatBeganLaterDoesNotUndoAFirstPull()
    {
        book.Take(Pull(0, end: PullEnd.Clear) with { First = true }, "1");
        book.Take(Pull(0, end: PullEnd.Clear), "1");
        Assert.That(book.Pulls.Single().OnePullClear, Is.True);
    }

    [Test]
    public void AVerdictReachedWithoutTheLiveSetupReplacesNothing()
    {
        var played = new PartySetup("Mana");
        book.Take(Pull(0, [2]) with { Setup = played }, "1", Live());
        Assert.That(book.Take(Pull(0, [3]) with { Setup = new() }, "2"), Is.EqualTo(Taken.LeftOut));
        Assert.That(book.Take(Pull(0, counts: false), "2"), Is.EqualTo(Taken.LeftOut));
        Assert.That(Stats("Alex Example").Total.BlamedFor, Is.EqualTo(1));
        Assert.That(book.Take(Pull(0, [3]) with { Setup = new("Mana") }, "2"), Is.EqualTo(Taken.Updated));
        Assert.That(Stats("Alex Example").Total.BlamedFor, Is.Zero);
    }

    [Test]
    public void ARestartIsLeftOutAndDropsAnEarlierVerdictUnlessCorrected()
    {
        Assert.That(book.Take(Pull(0, counts: false), "1"), Is.EqualTo(Taken.LeftOut));
        Assert.That(book.Pulls, Is.Empty);

        book.Take(Pull(0, [2]), "1");
        book.Take(Pull(5, [2]), "1");
        book.Correct(Day.AddMinutes(5), Duty, []);
        book.Take(Pull(0, counts: false), "2");
        book.Take(Pull(5, counts: false), "2");
        Assert.That(book.Pulls.Single().Start, Is.EqualTo(Day.AddMinutes(5)));
    }

    [Test]
    public void ALogRecordedBySomeoneElseIsNotMine()
    {
        Assert.That(book.Take(Pull(0, recorder: 2), "1"), Is.EqualTo(Taken.NotMine));
        Assert.That(book.Take(Pull(0, recorder: 0), "1"), Is.EqualTo(Taken.NotMine));
        Assert.That(book.Find("Blair Sample"), Is.Empty);
    }

    [Test]
    public void ARenamedCharacterKeepsTheRecordWithoutTheOldName()
    {
        book.Take(Pull(0, [2]), "1", Live((2, 20, "Alex Example", "Tonberry")));
        book.Take(Pull(60, [], [Me, new(9, "Casey Changed", "Ramuh")]), "1", Live((9, 20, "Casey Changed", "Ramuh")));

        Assert.That(Stats("Casey Changed").Total, Has.Property("Pulls").EqualTo(2).And.Property("BlamedFor").EqualTo(1));
        Assert.That(book.Find("Alex Example"), Is.Empty);
        Assert.That(Newtonsoft.Json.JsonConvert.SerializeObject(book), Does.Not.Contain("Alex"));

        // An older log still finds them; a later one means whoever took the name.
        book.Take(Pull(30), "1");
        Assert.That(Stats("Casey Changed").Total.Pulls, Is.EqualTo(3));
        book.Take(Pull(90), "1");
        Assert.That(Stats("Casey Changed").Total.Pulls, Is.EqualTo(3));
        Assert.That(Stats("Alex Example").Total.Pulls, Is.EqualTo(1));
    }

    [Test]
    public void AnotherCharacterTakingANameGetsARecordOfTheirOwn()
    {
        book.Take(Pull(0, [2]), "1", Live((2, 20, "Alex Example", "Tonberry")));
        book.Take(Pull(60), "1", Live((2, 21, "Alex Example", "Tonberry")));

        Assert.That(Stats("Alex Example").Total, Has.Property("Pulls").EqualTo(1).And.Property("BlamedFor").EqualTo(0));
        Assert.That(PersonStats.Of(book, book.Get(20ul)!).Total.BlamedFor, Is.EqualTo(1));
        Assert.That(book.Get(20ul)!.FullName, Does.Not.Contain("Alex"));
    }

    [Test]
    public void SomeoneKnownFromOldLogsIsRecognisedOnceTheClientNamesThem()
    {
        book.Take(Pull(0, [2]), "1");
        book.Take(Pull(60), "1", Live((2, 20, "Alex Example", "Tonberry")));
        Assert.That(PersonStats.Of(book, book.Get(20ul)!).Total.Pulls, Is.EqualTo(2));

        // Renamed, with the new name already on record from a log.
        book.Take(Pull(120, [2], [Me, new(2, "Casey Changed", "Ramuh")]), "1");
        book.Take(Pull(180, [], [Me, new(2, "Casey Changed", "Ramuh")]), "1", Live((2, 20, "Casey Changed", "Ramuh")));
        Assert.That(Stats("Casey Changed").Total, Has.Property("Pulls").EqualTo(4).And.Property("BlamedFor").EqualTo(2));
    }

    [Test]
    public void AReusedEntityIdDoesNotLendItsOldOwnersCharacter()
    {
        book.Take(Pull(0), "1", Live((2, 77, "Someone Else", "Ramuh")));
        Assert.That(book.Get(77ul), Is.Null);
        Assert.That(Stats("Alex Example").Total.Pulls, Is.EqualTo(1));
    }

    [Test]
    public void AForgottenPersonStaysGoneWhenTheSamePullIsReadAgain()
    {
        book.Take(Pull(0, [2, 3]), "1");
        book.Forget(book.Find("Alex Example").Single().Id);
        book.Take(Pull(0, [2, 3]), "2");

        Assert.That(book.Find("Alex Example"), Is.Empty);
        Assert.That(Stats("Blair Sample").Total.Shared, Is.EqualTo(1));
        book.Forget(book.Find("Blair Sample").Single().Id);
        Assert.That(book.Pulls, Is.Empty);
    }

    [Test]
    public void SeatsWithoutAHomeWorldAreNotKept()
    {
        book.Take(Pull(0, null, [Me, Blair, new(2, "Alex Example", "")]), "1");
        Assert.That(book.Find("Alex Example"), Is.Empty);
    }

    [Test]
    public void TheTextTellsAProvisionalRatingFromASettledOneAndGivesNoPercentages()
    {
        for (var i = 0; i < 29; i++) book.Take(Pull(i * 5, i < 4 ? [2] : null), "1");
        string Text() => string.Join('\n', RecordText.Lines(Stats("Alex Example"), _ => "Duty"));
        Assert.That(Text(), Does.Contain("29 pulls together").And.Contain("Blamed for 4 of the 29 wipes").And.Contain("provisional after 29 pulls").And.Not.Contain("%"));

        book.Take(Pull(500), "1");
        Assert.That(Text(), Does.Contain($"Fluffiness {Stats("Alex Example").Rating.Value}.").And.Not.Contain("provisional"));
    }

    [Test]
    public void LookupIgnoresCaseAndAsksForTheWorldWhenTwoShareAName()
    {
        book.Take(Pull(0, null, [Me, Alex, new(4, "Alex Example", "Ramuh")]), "1");
        Assert.That(RaidRecord.Answer(book, "alex example", _ => "").Single(), Does.Contain("Alex Example@Ramuh, Alex Example@Tonberry"));
        Assert.That(RaidRecord.Answer(book, " ALEX example@ramuh ", _ => "")[0], Does.StartWith("Alex Example@Ramuh: 1 pull together"));
        Assert.That(RaidRecord.Answer(book, "Nobody Here", _ => "").Single(), Does.StartWith("No record of Nobody Here."));
    }

    private static PullFacts Told(int minute, uint[] fault, string headline, params Seat[] party)
        => Pull(minute, fault, party.Length == 0 ? null : party) with { Detail = new(headline, "Towers at 1:00", "P1", "", "", [new(60, headline)], [], [], []) };

    private string Headline(int pull) => book.Pulls[pull].Detail!.WithNames(id => book.Get(id)?.Name ?? "someone").Headline;

    [Test]
    public void AReviewOnRecordFollowsARenameAndLosesWhoeverIsForgotten()
    {
        const string told = "Alex Example stood in Blair Sample's tower.";
        book.Take(Told(0, [2], told), "1", Live((2, 20, "Alex Example", "Tonberry")));
        Assert.That(Newtonsoft.Json.JsonConvert.SerializeObject(book.Pulls), Does.Not.Contain("Alex").And.Not.Contain("Blair"));
        Assert.That(Headline(0), Is.EqualTo(told));

        book.Take(Pull(60, null, [Me, new(9, "Casey Changed", "Ramuh")]), "1", Live((9, 20, "Casey Changed", "Ramuh")));
        book.Forget(book.Find("Blair Sample").Single().Id);
        Assert.That(Headline(0), Is.EqualTo("Casey Changed stood in someone's tower."));

        book.Take(Told(0, [2], told), "2");
        Assert.That(Headline(0), Is.EqualTo("Casey Changed stood in someone's tower."));
    }

    [Test]
    public void AReviewSurvivesTwoRecordsBecomingOne()
    {
        book.Take(Pull(0), "1", Live((2, 20, "Alex Example", "Tonberry")));
        book.Take(Told(60, [2], "Casey Changed fell.", Me, new(2, "Casey Changed", "Ramuh")), "1");
        book.Take(Pull(120, null, [Me, new(2, "Casey Changed", "Ramuh")]), "1", Live((2, 20, "Casey Changed", "Ramuh")));
        Assert.That(Headline(1), Is.EqualTo("Casey Changed fell."));
    }

    [Test]
    public void AReadingWithoutDetailsKeepsTheOnesOnRecord()
    {
        book.Take(Told(0, [2], "Alex Example fell."), "1");
        book.Take(Pull(0, [2]), "2");
        Assert.That(Headline(0), Is.EqualTo("Alex Example fell."));
    }

    [Test]
    public void PullsCanBeNarrowedByPersonDutyKindAndMechanic()
    {
        book.Take(Pull(0, [2], mechanic: "Towers"), "1");
        book.Take(Pull(5, [3], mechanic: "Spread"), "1");
        book.Take(Pull(10, [2], mechanic: "Spread") with { Territory = 1238 }, "1");
        book.Take(Pull(15, end: PullEnd.Clear), "1");
        book.Take(Pull(20, null, [Me, Blair]), "1");
        book.Correct(Day.AddMinutes(20), Duty, []);
        var alex = book.Find("Alex Example").Single().Id;
        int[] Minutes(PullFilter f) => book.Pulls.Where(f.Matches).Select(p => (int)(p.Start - Day).TotalMinutes).ToArray();

        Assert.That(Minutes(new()), Is.EqualTo(new[] { 0, 5, 10, 15, 20 }));
        Assert.That(Minutes(new(alex)), Is.EqualTo(new[] { 0, 5, 10, 15 }));
        Assert.That(Minutes(new(alex, Kind: PullKind.Blamed)), Is.EqualTo(new[] { 0, 10 }));
        Assert.That(Minutes(new(alex, 1238)), Is.EqualTo(new[] { 10 }));
        Assert.That(Minutes(new(null, Duty, PullKind.Blamed, "Spread")), Is.EqualTo(new[] { 5 }));
        Assert.That(Minutes(new(Kind: PullKind.Clears)), Is.EqualTo(new[] { 15 }));
        Assert.That(Minutes(new(Kind: PullKind.Corrected)), Is.EqualTo(new[] { 20 }));
        Assert.That(PersonRow.All(book, 1238).Single(r => r.Id == alex), Has.Property("Pulls").EqualTo(1));
    }
}
