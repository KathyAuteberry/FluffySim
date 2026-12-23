using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;

namespace AnoMech.Tests.Postmortem.Stats;

public class RatingsTests
{
    private const uint Duty = 1363, Other = 1238;
    private static readonly DateTimeOffset Day = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly int[] Party = [1, 2, 3, 4, 5, 6, 7, 8];

    private readonly List<SavedPull> pulls = [];

    [SetUp] public void SetUp() => pulls.Clear();

    // The cause at `at`, the wipe ten seconds later. Without anyone at fault no cause was found, only a death.
    private SavedPull Wipe(double at, int[] fault, int[]? party = null, bool certain = true, uint duty = Duty)
    {
        var pull = new SavedPull
        {
            Start = Day.AddMinutes(pulls.Count * 15), Territory = duty, Length = at + 10, End = PullEnd.Wipe, Certain = certain, Mechanic = fault.Length == 0 ? "" : "Towers",
            Party = [.. party ?? Party], Verdict = new(fault, fault.Length),
            Detail = new("", "", "", "", "", fault.Length == 0 ? [new(at + 10, "wiped")] : [new(at, "cause"), new(at + 10, "wiped")], [new(at, "died")], [], []),
        };
        pulls.Add(pull);
        return pull;
    }

    private SavedPull Clear(int[]? party = null)
    {
        var pull = new SavedPull { Start = Day.AddMinutes(pulls.Count * 15), Territory = Duty, Length = 1000, End = PullEnd.Clear, Party = [.. party ?? Party] };
        pulls.Add(pull);
        return pull;
    }

    private int Value(int person, uint? duty = null) => new Ratings(pulls).Of(person, duty).Value;

    [Test]
    public void BlameTakenInTurnsLeavesEverybodyAverageHoweverMuchTheyPull()
    {
        for (var i = 0; i < 400; i++) Wipe(60, [i % 8 + 1]);
        var all = Party.Select(p => Value(p)).ToList();
        Assert.That(all, Is.All.InRange(985, 1015));
    }

    [Test]
    public void BeingBlamedLessThanTheOthersIsHigherAndMoreIsLower()
    {
        for (var i = 0; i < 60; i++) Wipe(60, [i % 3 == 0 ? 2 : 3 + i % 6]);
        Assert.That(Value(1), Is.GreaterThan(1100));
        Assert.That(Value(2), Is.LessThan(900));
    }

    [Test]
    public void GettingPastWhatManyFailIsWorthMore()
    {
        for (var i = 0; i < 20; i++) Wipe(60, [3], [3, 4, 5, 6, 7, 8]);
        Wipe(200, [4], [3, 4, 5, 6, 7, 8]);
        // Person 1 lives through the hard mechanic at 1:00, person 2 only through what comes before it.
        for (var i = 0; i < 10; i++) Wipe(100, [], [1]);
        for (var i = 0; i < 10; i++) Wipe(50, [], [2]);
        Assert.That(Value(1), Is.GreaterThan(1000));
        Assert.That(Value(2), Is.EqualTo(1000));
    }

    [Test]
    public void AWipeNobodyIsBlamedForCostsNobodyAnything()
    {
        for (var i = 0; i < 30; i++) Wipe(60, [i % 8 + 1]);
        var before = Party.Select(p => new Ratings(pulls).Of(p)).ToList();
        pulls.Insert(0, new() { Start = Day.AddDays(-1), Territory = Duty, Length = 30, End = PullEnd.Wipe, Party = [.. Party] });
        var after = Party.Select(p => new Ratings(pulls).Of(p)).ToList();
        Assert.That(after.Select(r => (r.Blame, r.Expected)), Is.EqualTo(before.Select(r => (r.Blame, r.Expected))));
    }

    [Test]
    public void SharedAndLikelyBlameCostLess()
    {
        for (var i = 0; i < 10; i++) Clear();
        Wipe(60, [1]);
        Wipe(60, [2], certain: false);
        Wipe(60, [3, 4, 5]);
        var ratings = new Ratings(pulls);
        Assert.That(ratings.Of(1).Value, Is.LessThan(ratings.Of(2).Value));
        Assert.That(ratings.Of(2).Value, Is.LessThan(ratings.Of(3).Value));
        Assert.That(ratings.Of(3).Value, Is.LessThan(ratings.Of(6).Value));
    }

    [Test]
    public void AFewPullsStayNearTheStartAndAreProvisional()
    {
        for (var i = 0; i < 100; i++) Wipe(60, [i % 7 + 2], [2, 3, 4, 5, 6, 7, 8]);
        Wipe(60, [1]);
        Wipe(60, [1]);
        var r = new Ratings(pulls).Of(1);
        Assert.That((r.Pulls, r.Settled), Is.EqualTo((2, false)));
        Assert.That(r.Value, Is.InRange(880, 999));
        Assert.That(new Ratings(pulls).Of(99), Has.Property("Value").EqualTo(Rating.Average).And.Property("Settled").False);
    }

    [Test]
    public void RecentPullsMatterMore()
    {
        for (var i = 0; i < 200; i++) Wipe(60, [i < 50 ? 1 : i >= 150 ? 2 : 3 + i % 6]);
        Assert.That(Value(1), Is.GreaterThan(Value(2)));
    }

    [Test]
    public void ACorrectionCountsInsteadOfTheVerdict()
    {
        for (var i = 0; i < 40; i++) Wipe(60, [i % 8 + 1]);
        var wrong = Wipe(60, [1]);
        var blamed = Value(1);
        wrong.Correction = new([2], 1);
        Assert.That(Value(1), Is.GreaterThan(blamed));
        wrong.Correction = null;
        Assert.That(Value(1), Is.EqualTo(blamed));
    }

    [Test]
    public void TheOrderPullsWereReadInMakesNoDifference()
    {
        var random = new Random(7);
        for (var i = 0; i < 150; i++) Wipe(random.Next(1, 20) * 30, i % 5 == 0 ? [] : [random.Next(1, 9)], duty: i % 3 == 0 ? Other : Duty);
        uint?[] duties = [null, Duty, Other];
        List<int> All() => duties.SelectMany(d => Party.Select(p => Value(p, d))).ToList();
        var before = All();
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pulls));
        Assert.That(All(), Is.EqualTo(before));
    }

    [Test]
    public void EachDutyHasItsOwnRatingAndTogetherTheyMakeTheOverallOne()
    {
        for (var i = 0; i < 40; i++) Wipe(60, [i % 2 == 0 ? 1 : 2 + i % 7], duty: Duty);
        for (var i = 0; i < 40; i++) Wipe(60, [2 + i % 7], duty: Other);
        Assert.That(Value(1, Duty), Is.LessThan(Value(1)));
        Assert.That(Value(1), Is.LessThan(Value(1, Other)));
        Assert.That(new Ratings(pulls).Of(1, Other).Pulls, Is.EqualTo(40));
    }

    private double Expected(int person) => new Ratings(pulls).Of(person).Expected;

    [Test]
    public void AClearEarnsAtLeastAsMuchAsAnyOtherPull()
    {
        for (var i = 0; i < 40; i++) Wipe(60 + i * 30, [i % 7 + 2], [2, 3, 4, 5, 6, 7, 8]);
        Wipe(1300, [], [20]);
        // Shorter than the longest wipes, as the party did more damage.
        pulls.Add(new() { Start = Day.AddDays(1), Territory = Duty, Length = 700, End = PullEnd.Clear, Party = [21] });
        Assert.That(Expected(21), Is.GreaterThan(0).And.EqualTo(Expected(20)).Within(1e-9));
        Assert.That(Value(21), Is.GreaterThan(1000));
    }

    [Test]
    public void AOnePullClearEarnsHalfAsMuchAgain()
    {
        for (var i = 0; i < 40; i++) Wipe(60, [i % 7 + 2], [2, 3, 4, 5, 6, 7, 8]);
        Clear([20]).First = true;
        Clear([21]);
        Wipe(500, [], [22]).First = true;
        Assert.That(Expected(20), Is.EqualTo(1.5 * Expected(21)).Within(1e-9));
        Assert.That(Expected(22), Is.EqualTo(Expected(21)).Within(1e-9));
        Assert.That(new[] { 20, 21, 22 }.Select(p => new Ratings(pulls).Of(p)).Select(r => (r.Clears, r.OnePullClears)), Is.EqualTo(new[] { (1, 1), (1, 0), (0, 0) }));
        Assert.That(Value(20) - Value(21), Is.Positive.And.LessThan(Value(21) - 1000));
    }

    [Test]
    public void AClearWhereNobodyWasEverBlamedAddsNothing()
    {
        Clear().First = true;
        Assert.That(Value(1), Is.EqualTo(Rating.Average));
    }

    [Test]
    public void TheListOfPeopleHasEveryDutyWhateverItIsNarrowedTo()
    {
        for (var i = 0; i < 40; i++) Wipe(60, [i % 2 == 0 ? 1 : 2 + i % 7], duty: Duty);
        for (var i = 0; i < 50; i++) Wipe(60, [2 + i % 7], duty: Other);
        Wipe(60, [], [2], duty: Duty);
        var book = new RecordBook();
        book.People.AddRange(Party.Select(p => new Person { Id = p, Name = $"Player {p}", World = "Atomos" }));
        book.Pulls.AddRange(pulls);
        var ratings = new Ratings(pulls);

        var row = PersonRow.All(book, Duty).Single(r => r.Id == 1);
        Assert.That((row.Rating, row.Overall), Is.EqualTo((ratings.Of(1, Duty), ratings.Of(1))));
        Assert.That(row.ByDuty, Is.EqualTo(new[] { new DutyRating(Other, ratings.Of(1, Other)), new DutyRating(Duty, ratings.Of(1, Duty)) }));
        Assert.That(PersonStats.Of(book, book.Get(1)!).ByDuty, Is.EqualTo(row.ByDuty));
        // One pool of pulls, not an average of the two.
        Assert.That(row.Overall.Pulls, Is.EqualTo(row.ByDuty.Sum(d => d.Rating.Pulls)));
    }
}
