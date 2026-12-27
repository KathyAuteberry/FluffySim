using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative.Forsaken;
using AnoMech.Scenarios.DmuNative.GravenImage1;
using AnoMech.Scenarios.DmuNative.GravenImage2;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using AnoMech.Scenarios.DmuNative.Trine;
using AnoMech.Scenarios.FruNative.CrystallizeTime;
using AnoMech.Windows;

namespace AnoMech.Tests.Postmortem.Stats;

public class PracticeTests
{
    private const uint Dmu = ReviewDuties.DancingMad;
    private const int Me = 1;
    private static readonly DateTimeOffset Day = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private RecordBook book = null!;

    [SetUp]
    public void SetUp()
    {
        book = new();
        for (var i = 1; i <= 8; i++) book.People.Add(new() { Id = i, Name = $"Player {i}", World = "Atomos", Me = i == Me });
    }

    private SavedPull Wipe(string mechanic, double at, params int[] fault)
    {
        var pull = new SavedPull
        {
            Start = Day.AddMinutes(book.Pulls.Count * 15), Territory = Dmu, Length = at + 10, End = PullEnd.Wipe, Certain = true, Mechanic = mechanic,
            Party = [1, 2, 3, 4, 5, 6, 7, 8], Verdict = new(fault, fault.Length),
            Detail = new("", "", "", "", "", [new(at, "cause")], [new(at, "died")], [], []),
        };
        book.Pulls.Add(pull);
        return pull;
    }

    private void Others(int count)
    {
        for (var i = 0; i < count; i++) Wipe("Forsaken", 260, 2 + i % 7);
    }

    private Practice Advice(Func<Type, string?, bool>? practisable = null, Func<uint, string?>? chosen = null) => Practice.For(book, chosen ?? (_ => null), practisable ?? ((_, _) => true));

    [Test]
    public void TheMechanicBlamedOnThePlayerMostIsSuggestedWithItsNumbers()
    {
        Others(30);
        Wipe("Double-trouble Trap", 49, Me);
        var last = Wipe("Double-trouble Trap", 49, Me).Start;
        Wipe("Mystery Magic", 38, 2);
        var advice = Advice();
        Assert.That(advice, Is.EqualTo(new Practice(PracticeAdvice.Practise, 33, typeof(DmuGravenImage1Scenario), Dmu, 2, 0, 33, last)));
        Assert.That(advice.Text("Graven Image 1"), Is.EqualTo($"Worth a little practice: Graven Image 1. 2 of your 33 pulls that got there ended in a wipe blamed on you, the last on {last.LocalDateTime:yyyy-MM-dd}."));
        Assert.That((advice with { Shared = 1 }).Text("X"), Does.Contain("blamed on you (1 of them shared with others), the last"));
    }

    [Test]
    public void PullsThatEndedEarlierAreNotTries()
    {
        Others(30);
        for (var i = 0; i < 5; i++) Wipe("Double-trouble Trap", 49, 2 + i);
        Wipe("Trine", 350, Me);
        Wipe("Trine", 360, Me);
        Assert.That(Advice(), Has.Property(nameof(Practice.Tries)).EqualTo(2));
    }

    [Test]
    public void TooFewPullsAndNothingOutstandingAreSaid()
    {
        Wipe("Forsaken", 260, Me);
        Wipe("Forsaken", 260, Me);
        Assert.That(Advice().Advice, Is.EqualTo(PracticeAdvice.TooFewPulls));
        book.Pulls.Clear();
        Others(40);
        Wipe("Trine", 350, Me);
        Assert.That(Advice().Advice, Is.EqualTo(PracticeAdvice.NothingStandsOut));
        // As often as everybody else.
        Wipe("Forsaken", 260, Me);
        Wipe("Forsaken", 260, Me);
        Assert.That(Advice().Advice, Is.EqualTo(PracticeAdvice.NothingStandsOut));
    }

    [Test]
    public void RecentCertainAndUnsharedBlameWeighsMore()
    {
        Wipe("Trine", 350, Me);
        Wipe("Trine", 350, Me);
        Others(250);
        Wipe("Double-trouble Trap", 49, Me);
        Wipe("Double-trouble Trap", 49, Me);
        Assert.That(Advice().Scenario, Is.EqualTo(typeof(DmuGravenImage1Scenario)));
        foreach (var pull in book.Pulls.TakeLast(2)) (pull.Certain, pull.Verdict) = (false, new([Me], 8));
        Assert.That(Advice().Scenario, Is.EqualTo(typeof(DmuTrineScenario)));
    }

    [Test]
    public void ACorrectionReplacesTheVerdict()
    {
        Others(30);
        Wipe("Trine", 350, Me).Correction = new([2], 1);
        Wipe("Trine", 350, Me);
        Assert.That(Advice().Advice, Is.EqualTo(PracticeAdvice.NothingStandsOut));
        Wipe("Trine", 350, 2).Correction = new([Me], 1);
        Assert.That(Advice().Scenario, Is.EqualTo(typeof(DmuTrineScenario)));
    }

    [Test]
    public void AWorseMechanicWithoutAScenarioIsPassedOver()
    {
        Others(30);
        for (var i = 0; i < 4; i++) Wipe("Hyperdrive", 66, Me);
        Wipe("Trine", 350, Me);
        Wipe("Trine", 350, Me);
        Assert.That(Advice().Scenario, Is.EqualTo(typeof(DmuTrineScenario)));
        Assert.That(Advice((s, _) => s != typeof(DmuTrineScenario)).Advice, Is.EqualTo(PracticeAdvice.NothingStandsOut));
    }

    [Test]
    public void StrategyAndSeatComeFromTheNewestPullUnlessChosen()
    {
        Others(30);
        Wipe("Trine", 350, Me).Setup = new("Elemental", PartyRole.OffTank);
        Wipe("Trine", 350, Me).Setup = new("Mana");
        Assert.That((Advice().Strategy, Advice().Seat), Is.EqualTo(("Mana", (PartyRole?)PartyRole.OffTank)));
        Assert.That(Advice(chosen: _ => "Elemental").Strategy, Is.EqualTo("Elemental"));
    }

    [TestCase(49, typeof(DmuGravenImage1Scenario))]
    [TestCase(118, typeof(DmuGravenImage2Scenario))]
    [TestCase(168, typeof(DmuGravenImage3Scenario))]
    public void AMechanicThatComesAgainBelongsToTheScenarioOfItsTime(double at, Type scenario)
    {
        var pull = Wipe("Double-trouble Trap", at, Me);
        Assert.That(PracticeMap.ScenarioFor(pull), Is.EqualTo(scenario));
        pull.Detail = null;
        Assert.That(PracticeMap.ScenarioFor(pull), Is.Null);
        pull.Mechanic = "Forsaken";
        Assert.That(PracticeMap.ScenarioFor(pull), Is.EqualTo(typeof(DmuForsakenScenario)));
    }

    [Test]
    public void EveryMappedScenarioIsNativeInTheCatalogAndOfThatDuty()
    {
        var catalog = ScenarioCatalog.Create();
        Assert.Multiple(() =>
        {
            foreach (var row in PracticeMap.Rows.DistinctBy(r => (r.Duty, r.Scenario)))
            {
                Assert.That(row.Scenario.Namespace, Does.Match(@"^AnoMech\.Scenarios\.\w+Native\."), $"{row.Scenario}");
                var found = catalog.Scenarios.Where(s => s.GetType() == row.Scenario).ToList();
                Assert.That(found, Has.Count.EqualTo(1), $"{row.Scenario}");
                Assert.That(found.Select(s => s.Phase.Zone.TerritoryId), Is.All.EqualTo(row.Duty), $"{row.Scenario}");
            }
        });
    }

    // A renamed mechanic would quietly never be suggested again.
    [Test]
    public void EveryMappedMechanicIsOneTheReviewNames()
    {
        var checks = Path.Combine(Repository(), "AnoMech", "Postmortem", "Checks");
        var sources = string.Concat(Directory.GetFiles(checks, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        // The second Mystery Magic gets its number, and a hit without a check its action name, only while a pull is read.
        string[] madeUp = ["Mystery Magic 2", "Spelldriver"];
        Assert.That(PracticeMap.Rows.Select(r => r.Mechanic).Distinct().Except(madeUp).Where(m => !sources.Contains($"\"{m}\"") && !sources.Contains($"\"the {m}\"")), Is.Empty);
    }

    private static string Repository([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../.."));

    [Test]
    public void AScenarioNeedsTheStrategyThePlayerUses()
    {
        Assert.That(PracticeTip.Has(new DmuForsakenScenario(), "Mana"), Is.True);
        Assert.That(PracticeTip.Has(new DmuForsakenScenario(), null), Is.True);
        Assert.That(PracticeTip.Has(new DmuForsakenScenario(), "Elemental"), Is.False);
        Assert.That(PracticeTip.Has(new DmuTrineScenario(), "Elemental"), Is.True);
    }

    [Test]
    public void TheStrategyIsPreselectedWithoutReplacingAPickOfTheSameGroup()
    {
        var strats = new FruCrystallizeTimeScenario().AiStrats;
        var elemental = strats.ToList().FindIndex(s => s.Group == "Elemental");
        Assert.That(MainWindow.StrategyFor(strats, 0, "Elemental"), Is.EqualTo(elemental));
        Assert.That(MainWindow.StrategyFor(strats, elemental, "Elemental"), Is.EqualTo(elemental));
        Assert.That(MainWindow.StrategyFor(strats, 0, null), Is.Zero);
        Assert.That(MainWindow.StrategyFor(strats, 0, "Unknown"), Is.Zero);
    }
}
