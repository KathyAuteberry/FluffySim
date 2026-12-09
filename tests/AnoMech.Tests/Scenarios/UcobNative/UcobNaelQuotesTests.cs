using System.Linq;
using System.Reflection;
using AnoMech.Scenarios.UcobNative;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Tests;

public class UcobNaelQuotesTests
{
    private static ushort[] EveryYell => typeof(NpcYellId).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (ushort)f.GetValue(null)!).ToArray();

    [TestCaseSource(nameof(EveryYell))]
    public void EveryLineNaelCanSayIsDecoded(ushort yellId)
        => Assert.That(UcobNaelQuotes.All.ContainsKey(yellId), Is.True);

    [TestCaseSource(nameof(EveryYell))]
    public void TheKeywordsAppearInTheLineInTheOrderTheAttacksCome(ushort yellId)
    {
        var quote = UcobNaelQuotes.All[yellId];
        var text = quote.Text.ToLowerInvariant();
        var positions = quote.Keywords.Select(k => text.IndexOf(k.Word, System.StringComparison.Ordinal)).ToArray();
        Assert.That(positions, Has.All.GreaterThanOrEqualTo(0));
        Assert.That(positions, Is.Ordered.And.Unique);
    }

    [TestCaseSource(nameof(EveryYell))]
    public void TheNoteQuotesTheLineNamesEachKeywordAndGivesTheOrder(ushort yellId)
    {
        var quote = UcobNaelQuotes.All[yellId];
        var note = UcobNaelQuotes.Note(yellId, 10f, 15f);
        Assert.That(note.Lines[0], Does.Contain(quote.Text));
        for (var i = 0; i < quote.Keywords.Count; i++)
        {
            var keyword = quote.Keywords[i];
            Assert.That(note.Lines[i + 1], Does.Contain($"\"{keyword.Word}\"").And.Contain(keyword.Mechanic.Name));
        }
        Assert.That(note.Lines[^1], Is.EqualTo($"So: {string.Join(", then ", quote.Keywords.Select(k => k.Mechanic.Short))}."));
    }

    [Test]
    public void TheLinesDecodeAsTheElementalGuideReadsThem()
    {
        string Order(ushort id) => UcobNaelQuotes.Order(UcobNaelQuotes.All[id]);
        Assert.Multiple(() =>
        {
            Assert.That(Order(NpcYellId.DynamoThenChariot), Is.EqualTo("in, then out"));
            Assert.That(Order(NpcYellId.DynamoThenBeam), Is.EqualTo("in, then stack"));
            Assert.That(Order(NpcYellId.BeamThenChariot), Is.EqualTo("stack, then out"));
            Assert.That(Order(NpcYellId.BeamThenDynamo), Is.EqualTo("stack, then in"));
            Assert.That(Order(NpcYellId.RavenThenChariot), Is.EqualTo("spread, then out"));
            Assert.That(Order(NpcYellId.RavenThenDynamo), Is.EqualTo("spread, then in"));
            Assert.That(Order(NpcYellId.MeteorThenDalamud), Is.EqualTo("spread, then tank buster"));
            Assert.That(Order(NpcYellId.DalamudThenBeam), Is.EqualTo("tank buster, then stack"));
            Assert.That(Order(NpcYellId.RavenThenDynamoThenMeteor), Is.EqualTo("spread, then in, then spread"));
            Assert.That(Order(NpcYellId.DynamoThenRavenThenMeteor), Is.EqualTo("in, then spread, then spread"));
        });
    }
}
