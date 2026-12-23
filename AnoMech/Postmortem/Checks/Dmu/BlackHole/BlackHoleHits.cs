using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Postmortem.Checks.Dmu.BlackHole;

// Hits a player is only ever caught by when standing in the wrong place.
internal static class BlackHoleHits
{
    public const string Edict = "Damning Edict", Spark = "Black Hole", Slap = "Slap Happy", Look = "Look Upon Me and Despair",
        Thunder = "Thunder III", Implosion = "Implosion", Blizzard = "Blizzard III";

    private const uint BlackSpark = 0xBCCD;

    public static string? Dodgeable(Pull pull, Hit hit) => hit.Action switch
    {
        ActionId.SlapHappy_Slap or ActionId.SlapHappy_FinalSlap => Slap,
        ActionId.DamningEdict => Edict,
        BlackSpark => Spark,
        ActionId.LookUponMeAndDespair_Omen => Look,
        ActionId.Shockwave => Implosion,
        ActionId.BlizzardIII => Blizzard,
        ActionId.ThunderIII_Resolve when Clipped(pull, hit) => Thunder,
        _ => null,
    };

    public static string What(string mechanic, string names) => mechanic switch
    {
        Edict => $"{names} got caught in front of Chaos by Damning Edict",
        Spark => $"{names} ran into a black hole",
        Slap => $"{names} got hit by Slap Happy, which nobody should ever stand in",
        Look => $"{names} stood in the Look Upon Me and Despair line",
        Thunder => $"{names} stood in the tankbuster (Thunder III)",
        Implosion => $"{names} stood in an Implosion cone",
        _ => $"{names} stood in a Blizzard III puddle",
    };

    public static string Should(string mechanic) => mechanic switch
    {
        Edict => "Everyone has to be behind Chaos.",
        Spark => "The black holes hit whoever touches them.",
        Slap => "It covers one side of the arena and then the middle, so the other side is always safe.",
        Look => "The line runs through the middle along the way Kefka faces.",
        Thunder => "It goes to whoever is closest to Exdeath and hits everyone around them, so only the tanks belong there. Everyone else has to stay about 10 yalms away.",
        Implosion => "The cones go front and back, then to the sides, or the other way round.",
        _ => "The puddles land where people stood when the cast began.",
    };

    public static string Names(IEnumerable<string> names)
    {
        var list = names.Distinct().ToList();
        return list.Count == 1 ? list[0] : $"{string.Join(", ", list.Take(list.Count - 1))} and {list[^1]}";
    }

    // The buster goes to whoever is nearest Exdeath; anyone else in it stood too close to them. With both
    // tanks up, nobody else has any reason to be the nearest.
    private static bool Clipped(Pull pull, Hit hit)
    {
        if (pull.Get(hit.Target) is not { IsTank: false }) return false;
        return pull.Party.Count(m => m.IsTank && !pull.IsDead(m.Id, hit.T)) == 2 || pull.Hits.Any(h => h.Seq == hit.Seq && h.Source == hit.Source && h.Action == hit.Action && pull.Get(h.Target) is { IsTank: true });
    }

    public static bool FromEnemy(Hit hit) => !Pull.IsPlayer(hit.Source) && hit is { Damage: > 0, Kind: HitKind.Damage or HitKind.Blocked or HitKind.Parried };

    public static int Dead(Pull pull, double t) => pull.Party.Count(m => pull.IsDead(m.Id, t));
}
