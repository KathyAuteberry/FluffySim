using System.IO;
using System.IO.Compression;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

// The checks only know the spots Mana parties take, so for anyone else nobody is judged by them.
public sealed class DmuStrategyTests
{
    [Test]
    public void A_party_on_the_spots_mana_and_megabin_share_is_only_guessed_to_play_mana()
        => Assert.That(Analyzer.Context(Load("p1-clean")), Has.Property("Strategy").EqualTo("Mana").And.Property("StrategyIsGuess").True);

    // Whichever of the two it plays, the first two Graven Images are the same.
    [TestCase(null)]
    [TestCase("Elemental")]
    [TestCase("Mana")]
    public void The_opening_is_judged_as_surely_as_with_the_strategy_known(string? lastPicked)
    {
        var judged = 0;
        foreach (var fixture in new[] { "p1-fire-spread-overlap", "p1-fire-stack-short", "p1-trap-short", "p1-vulnerable-soak", "p1-vitrophyre-near-puddle", "p1-puddle-left-late" })
        {
            if (Analyzer.Context(Load(fixture)).Strategy == null) continue;
            judged++;
            var (known, guessed) = (Analyzer.Run(Load(fixture), new("Mana")).Cause!, Analyzer.Run(Load(fixture), new(LastPicked: lastPicked)).Cause!);
            Assert.That((guessed.Summary, guessed.Confidence), Is.EqualTo((known.Summary, known.Confidence)), fixture);
            Assert.That(guessed.AtFault.Select(m => m.Id), Is.EqualTo(known.AtFault.Select(m => m.Id)), fixture);
        }
        Assert.That(judged, Is.GreaterThan(0));
    }

    [Test]
    public void The_same_party_with_its_ranged_players_and_healers_swapped_shows_none()
    {
        var pull = Load("p1-clean");
        foreach (var (one, two) in new[] { (pull.Party.First(m => m.IsHealer), pull.Party.Last(m => m.IsHealer)), (pull.Party.Single(m => m.IsPhysRanged), pull.Party.Single(m => m.IsCaster)) })
            (one.Job, two.Job) = (two.Job, one.Job);
        Assert.That(Analyzer.Context(pull).Strategy, Is.Null);
    }

    // Jobs still settle the healers and the ranged players.
    [Test]
    public void Only_mana_seats_the_melee_by_their_spots([Values("Mana", "Elemental")] string strategy)
    {
        var pull = Load("p1-clean");
        Analyzer.Run(pull, new(strategy));
        Assert.That(pull.Get(PartyRole.MeleeDpsA) != null, Is.EqualTo(strategy == "Mana"));
        Assert.That(pull.Get(PartyRole.RegenHealer), Is.Not.Null);
    }

    [TestCase("p1-fire-spread-overlap")]
    [TestCase("forsaken-swapped-places")]
    [TestCase("tele-wrong-way")]
    [TestCase("tele-arrow-stolen")]
    [TestCase("black-hole-wrong-tether")]
    [TestCase("tele-trap-short")]
    public void Nobody_is_named_alone_for_being_off_a_mana_spot(string fixture)
    {
        Assert.That(Named(fixture, "Mana"), Is.Not.Empty);
        var others = Findings(fixture, "Elemental");
        Assert.That(others.Select(f => f.Summary + f.Detail + string.Concat(f.Evidence.Select(e => e.Text))), Has.None.Contains("their spot").And.None.Contains("TLB3").And.None.Contains("belonged"));
        Assert.That(Named(fixture, "Elemental"), Is.Not.EqualTo(Named(fixture, "Mana")));
    }

    [TestCase("p1-both-areas")]
    [TestCase("p1-trap-short")]
    [TestCase("p1-vulnerable-soak")]
    [TestCase("p1-fire-stack-short")]
    [TestCase("p1-puddle-left-late")]
    [TestCase("p3-opening-vacuum-wave-fall")]
    public void What_the_mechanic_itself_shows_still_names_the_same_players(string fixture)
        => Assert.That(Named(fixture, "Elemental"), Is.EqualTo(Named(fixture, "Mana")).And.Not.Empty);

    private static List<Finding> Findings(string fixture, string strategy)
    {
        var verdict = Analyzer.Run(Load(fixture), new(strategy));
        return [.. verdict.Chain, .. verdict.Others];
    }

    private static uint[] Named(string fixture, string strategy)
        => Analyzer.Run(Load(fixture), new(strategy)).Cause?.AtFault.Select(m => m.Id).Order().ToArray() ?? [];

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
