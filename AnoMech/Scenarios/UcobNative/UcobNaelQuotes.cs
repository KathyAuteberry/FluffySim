using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative;

// Each of Nael's lines names her next attacks in order, one keyword per attack.
public static class UcobNaelQuotes
{
    public sealed record Mechanic(string Name, string Short, string Meaning);

    public sealed record Keyword(string Word, Mechanic Mechanic);

    public sealed record Quote(ushort YellId, string Text, IReadOnlyList<Keyword> Keywords);

    public static readonly Mechanic Dynamo = new("Lunar Dynamo", "in", "get in, close to Nael");
    public static readonly Mechanic Chariot = new("Iron Chariot", "out", "get out, away from Nael");
    public static readonly Mechanic Beam = new("Thermionic Beam", "stack", "stack together");
    public static readonly Mechanic RavenDive = new("Raven Dive", "spread", "spread out, Nael leaps onto a player");
    public static readonly Mechanic MeteorStream = new("Meteor Stream", "spread", "spread out");
    public static readonly Mechanic DalamudDive = new("Dalamud Dive", "tank buster", "tank buster");

    public static readonly IReadOnlyDictionary<ushort, Quote> All = new Quote[]
    {
        new(NpcYellId.DynamoThenChariot, "O hallowed moon, shine you the iron path!", [new("hallowed moon", Dynamo), new("iron", Chariot)]),
        new(NpcYellId.DynamoThenBeam, "O hallowed moon, take fire and scorch my foes!", [new("hallowed moon", Dynamo), new("fire", Beam)]),
        new(NpcYellId.BeamThenChariot, "Blazing path, lead me to iron rule!", [new("blazing", Beam), new("iron", Chariot)]),
        new(NpcYellId.BeamThenDynamo, "Take fire, O hallowed moon!", [new("fire", Beam), new("hallowed moon", Dynamo)]),
        new(NpcYellId.RavenThenChariot, "From on high I descend, the iron path to walk!", [new("descend", RavenDive), new("iron", Chariot)]),
        new(NpcYellId.RavenThenDynamo, "From on high I descend, the hallowed moon to call!", [new("descend", RavenDive), new("hallowed moon", Dynamo)]),
        new(NpcYellId.MeteorThenDalamud, "Fleeting light! Amid a rain of stars, exalt you the red moon!",
            [new("stars", MeteorStream), new("red moon", DalamudDive)]),
        new(NpcYellId.DalamudThenBeam, "Fleeting light! 'Neath the red moon, scorch you the earth!", [new("red moon", DalamudDive), new("scorch", Beam)]),
        new(NpcYellId.RavenThenDynamoThenMeteor, "From on high I descend, the moon and stars to bring!",
            [new("descend", RavenDive), new("moon", Dynamo), new("stars", MeteorStream)]),
        new(NpcYellId.DynamoThenRavenThenMeteor, "From hallowed moon I descend, a rain of stars to bring!",
            [new("hallowed moon", Dynamo), new("descend", RavenDive), new("stars", MeteorStream)]),
        new(NpcYellId.ChariotThenBeamThenRaven, "Unbending iron, take fire and descend!", [new("iron", Chariot), new("fire", Beam), new("descend", RavenDive)]),
        new(NpcYellId.ChariotThenRavenThenBeam, "Unbending iron, descend with fiery edge!", [new("iron", Chariot), new("descend", RavenDive), new("fiery", Beam)]),
        new(NpcYellId.DynamoThenRavenThenBeam, "From hallowed moon I descend, upon burning earth to tread!",
            [new("hallowed moon", Dynamo), new("descend", RavenDive), new("burning", Beam)]),
        new(NpcYellId.DynamoThenChariotThenRaven, "From hallowed moon I bare iron, in my descent to wield!",
            [new("hallowed moon", Dynamo), new("iron", Chariot), new("descent", RavenDive)]),
    }.ToDictionary(q => q.YellId);

    public static string Order(Quote quote) => string.Join(", then ", quote.Keywords.Select(k => k.Mechanic.Short));

    public static LearnNote Note(ushort yellId, float at, float until)
    {
        var quote = All[yellId];
        var lines = new List<string> { $"\"{quote.Text}\"" };
        lines.AddRange(quote.Keywords.Select((k, i) => $"{i + 1}. \"{k.Word}\" = {k.Mechanic.Name}: {k.Mechanic.Meaning}."));
        lines.Add($"So: {Order(quote)}.");
        return new LearnNote(at, until, "Nael's quote", lines);
    }
}
