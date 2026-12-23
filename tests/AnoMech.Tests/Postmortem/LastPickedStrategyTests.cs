using System.IO;
using System.IO.Compression;
using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

public sealed class LastPickedStrategyTests
{
    private const string Mana = "Mana", Elemental = "Elemental", Assuming = " (assuming Yan)";

    [Test]
    public void The_order_is_the_given_strategy_then_the_last_pick_then_what_the_pull_resembles()
    {
        var shows = Load("p1-clean");
        var silent = Load("trine-clean");

        Assert.That(Analyzer.Context(shows, new(Elemental, LastPicked: Mana)), Has.Property("Strategy").EqualTo(Elemental).And.Property("StrategyIsGuess").False);
        Assert.That(Analyzer.Context(shows, new(LastPicked: Elemental)), Has.Property("Strategy").EqualTo(Elemental).And.Property("StrategyIsGuess").True);
        Assert.That(Analyzer.Context(shows), Has.Property("Strategy").EqualTo(Mana).And.Property("StrategyIsGuess").True);
        Assert.That(Analyzer.Context(silent, new(LastPicked: Mana)), Has.Property("Strategy").EqualTo(Mana).And.Property("StrategyIsGuess").True);
        Assert.That(Analyzer.Context(silent), Has.Property("Strategy").Null.And.Property("StrategyIsGuess").False);
    }

    [TestCase("black-hole-wrong-tether")]
    [TestCase("tele-arrows-cancelled")]
    [TestCase("tele-trap-short")]
    public void The_last_pick_names_the_same_players_but_nobody_as_certain_who_is_not_named_without_it(string fixture)
    {
        Assert.That(Analyzer.Context(Load(fixture), new(LastPicked: Mana)).StrategyIsGuess, Is.True);
        var given = Findings(fixture, new(Mana));
        var guessed = Findings(fixture, new(LastPicked: Mana));
        var unknown = Findings(fixture, new());

        Assert.That(guessed.Select(Named), Is.EquivalentTo(given.Select(Named)));
        Assert.That(guessed.Where(f => f is { Confidence: Confidence.Certain, AtFault.Count: > 0 }).Select(Named),
            Is.SubsetOf(unknown.Where(f => f.Confidence == Confidence.Certain).Select(Named)));
    }

    [Test]
    public void A_name_that_rests_on_the_last_pick_drops_from_certain_to_likely()
    {
        var fixtures = new[] { "black-hole-wrong-tether", "tele-arrows-cancelled", "tele-trap-short", "tele-wrong-way" };
        var lowered = fixtures.SelectMany(f => Findings(f, new(Mana)).Where(x => x is { Confidence: Confidence.Certain, AtFault.Count: > 0 })
            .Where(x => Findings(f, new(LastPicked: Mana)).Single(g => Named(g) == Named(x)).Confidence == Confidence.Likely));
        Assert.That(lowered, Is.Not.Empty);
    }

    [TestCase("black-hole-wrong-tether")]
    [TestCase("tele-arrows-cancelled")]
    [TestCase("tele-trap-short")]
    public void A_player_named_only_because_of_the_last_pick_is_named_as_assuming_yan(string fixture)
    {
        string Who(Finding f) => $"{f.T:F2} {f.Mechanic} {string.Join(",", f.AtFault.Select(m => m.Id).Order())}";
        var unknown = Findings(fixture, new()).Select(Who).ToHashSet();
        var named = Findings(fixture, new(LastPicked: Mana)).Where(f => f.AtFault.Count > 0).ToList();

        Assert.That(named.Any(f => f.Summary.EndsWith(Assuming)), Is.True);
        Assert.That(named.Where(f => !unknown.Contains(Who(f))).Select(f => f.Summary), Has.All.EndsWith(Assuming));
        Assert.That(Findings(fixture, new(Mana)).Select(f => f.Summary), Has.None.Contains(Assuming));
    }

    [Test]
    public void What_the_mechanic_itself_shows_stays_certain()
    {
        var given = Findings("p3-opening-vacuum-wave-fall", new(Mana)).First(f => f is { Confidence: Confidence.Certain, AtFault.Count: > 0 });
        Assert.That(Findings("p3-opening-vacuum-wave-fall", new(LastPicked: Mana)).Single(f => Named(f) == Named(given)).Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(Findings("p3-opening-vacuum-wave-fall", new(LastPicked: Mana)).Single(f => Named(f) == Named(given)).Summary, Does.Not.Contain(Assuming));
    }

    private static string Named(Finding f) => $"{f.T:F2} {f.Mechanic} {f.Summary.Replace(Assuming, "")}: {string.Join(",", f.AtFault.Select(m => m.Id).Order())}";

    private static List<Finding> Findings(string fixture, PartySetup setup)
    {
        var verdict = Analyzer.Run(Load(fixture), setup);
        return [.. verdict.Chain, .. verdict.Others];
    }

    private static Pull Load(string fixture)
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var packed = new GZipStream(File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", fixture + ".log.gz")), CompressionMode.Decompress))
            using (var plain = File.Create(path)) packed.CopyTo(plain);
            return PullReader.ReadAll(path, _ => true).Single();
        }
        finally { File.Delete(path); }
    }
}
