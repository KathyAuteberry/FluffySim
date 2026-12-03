using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.UcobNative;

// Nael's lines. Native speech bubbles are not simulated, so they go to the chat log.
public static class UcobQuotes
{
    public const string DynamoThenChariot = "O hallowed moon, shine you the iron path!";
    public const string DynamoThenBeam = "O hallowed moon, take fire and scorch my foes!";
    public const string BeamThenChariot = "Blazing path, lead me to iron rule!";
    public const string BeamThenDynamo = "Take fire, O hallowed moon!";
    public const string RavenThenChariot = "From on high I descend, the iron path to call!";
    public const string RavenThenDynamo = "From on high I descend, the hallowed moon to call!";
    public const string MeteorThenDalamud = "Fleeting light! Amid a rain of stars, exalt you the red moon!";
    public const string DalamudThenBeam = "Fleeting light! 'Neath the red moon, scorch you the earth!";
    public const string RavenThenDynamoThenMeteor = "From on high I descend, the moon and stars to bring!";
    public const string DynamoThenRavenThenMeteor = "From hallowed moon I descend, a rain of stars to bring!";

    public static void Say(SimWorld world, string line) => world.Announce($"Nael deus Darnus: {line}");
}
