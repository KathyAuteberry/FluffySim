using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Reading phase 1 out of a pull, shared by the phase 1 checks.
internal static class P1Log
{
    // Later phases reuse some of phase 1's actions.
    public const double End = 150;
    public const uint DamageDown = 0xB5F;

    private const float PlatformRadius = 20f;
    // A lethal hit's death line follows it by up to three seconds.
    private const double DeathDelay = 4;

    public static bool Fell(Death death) => death.KillerName == "";

    public static double LeftPlatform(Pull pull, Death fall)
        => pull.TrackOf(fall.Victim, fall.T - 6, fall.T).FirstOrDefault(p => p.At.Length() > PlatformRadius) is { T: > 0 } p ? p.T : fall.T;

    // Once a hit has killed somebody for good, what goes wrong afterwards no longer decided the pull.
    public static bool StillOpen(Pull pull, double t)
        => Judge.Collapse(pull) is not { } collapse || !pull.Deaths.Any(d => !Fell(d) && d.T >= collapse.T - 0.05 && d.T < t);

    // Everyone up and on the platform, so the strategy's spots and head counts apply.
    public static bool FullParty(Pull pull, double t)
        => pull.Party.Count == 8 && pull.Party.All(m => !pull.IsDead(m.Id, t) && At(pull, m.Id, t) is { } at && at.Length() < PlatformRadius + 0.5f);

    public static Vector2? At(Pull pull, uint member, double t) => pull.At(member, t) is { Age: < 1.5 } s ? s.At : null;

    // The hit killed its target, and the party never recovered from that death.
    public static bool Killed(Pull pull, Hit hit)
        => hit.HpBefore > 0 && AtOnce(pull, hit) >= hit.HpBefore && Judge.Collapse(pull) is { } collapse
           && pull.Deaths.Any(d => d.Victim == hit.Target && !Fell(d) && d.T >= collapse.T - 0.05 && d.T >= hit.T && d.T <= hit.T + DeathDelay);

    // Hits that land together all carry the health from before the first of them.
    public static int AtOnce(Pull pull, Hit hit)
        => pull.Hits.Where(h => h.Target == hit.Target && !Pull.IsPlayer(h.Source) && h.T > hit.T - 0.2 && h.T < hit.T + 0.35).Sum(h => h.Damage);

    public static List<uint> KilledBy(Pull pull, IEnumerable<Hit> hits) => hits.Where(h => Pull.IsPlayer(h.Target) && Killed(pull, h)).Select(h => h.Target).Distinct().ToList();

    public static bool WipedSoonAfter(Pull pull, double t) => pull.WipeAt is { } wipe && wipe >= t && wipe < t + 30;

    // Resolves of one action, each with only its player targets.
    public static List<List<Hit>> Resolves(Pull pull, uint action, double from, double to)
        => pull.Resolves(action, from, to).Select(g => g.Where(h => Pull.IsPlayer(h.Target)).ToList()).ToList();

    // True when the damaging Blizzard cones cast in this window cover south-west and north-east.
    public static bool? IceSouthwestNortheast(Pull pull, double from, double to)
    {
        if (pull.Casts.FirstOrDefault(c => c.Action is ActionId.BlizzardShown or ActionId.BlizzardHidden && c.T >= from && c.T <= to) is not { } cast) return null;
        // As the cast starts, its caster may still be logged facing the way it last did.
        var heading = pull.Hits.FirstOrDefault(h => h.Action == cast.Action && h.T > cast.T && h.T < cast.T + cast.Duration + 1.5) is { } hit ? hit.SourceHeading : cast.Heading;
        return MathF.Sin(heading) * MathF.Cos(heading) < 0;
    }

    // Parties stand further in than the strategy's diagram, on the same line from the middle.
    public static float OffSpot(Vector2 at, Vector2 spot)
    {
        var along = spot == Vector2.Zero ? 0f : Math.Clamp(Vector2.Dot(at, spot) / spot.LengthSquared(), 0.65f, 1f);
        return Vector2.Distance(at, spot * along);
    }

    // Who to name for a failure several players share: the one furthest off, and anyone about as far off.
    public static List<Member> MostOff(IEnumerable<(Member Member, float Off)> involved, float clear = 2f)
    {
        var ranked = involved.OrderByDescending(x => x.Off).ToList();
        return ranked.Where(x => x.Off >= ranked[0].Off - clear).Select(x => x.Member).ToList();
    }

    // One player alone in a stack while everyone it lacks stands in one place: that one is out of position, not the others.
    public static Member? Alone(Pull pull, IReadOnlyCollection<Hit> stack, IReadOnlyCollection<Member> missing, int needed)
        => needed > 2 && stack.Count == 1 && missing.Count == needed - 1 && Together(pull, missing, stack.First().T) ? pull.Get(stack.First().Target) : null;

    public static bool Together(Pull pull, IReadOnlyCollection<Member> members, double t)
    {
        var at = members.Select(m => At(pull, m.Id, t)).ToList();
        return at.All(a => a != null && at.All(b => b != null && Vector2.Distance(a.Value, b.Value) < 5));
    }

    public static List<Member> Members(Pull pull, IEnumerable<uint> ids) => ids.Distinct().Select(pull.Get).OfType<Member>().ToList();

    public static string Names(IEnumerable<Member> members)
    {
        var names = members.Select(m => m.Name).ToList();
        return names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }

    public static string Names(Pull pull, IEnumerable<uint> ids) => Names(Members(pull, ids));

    public static string Were(IReadOnlyCollection<Member> members) => members.Count == 1 ? "was" : "were";

    public static string Place(Vector2 at)
    {
        if (at.Length() < 3f) return "the middle";
        string[] names = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"];
        var name = names[(int)MathF.Round(MathF.Atan2(at.X, at.Y) / (MathF.PI / 4f) + 8f) % 8];
        return at.Length() > 13f ? $"the {name} edge" : $"the {name}";
    }

    public static string Thousands(int amount) => string.Create(CultureInfo.InvariantCulture, $"{amount / 1000.0:F0}k");
    public static string Yalms(float distance) => string.Create(CultureInfo.InvariantCulture, $"{distance:F1}y");
}
