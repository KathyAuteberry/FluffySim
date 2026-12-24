using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

internal enum LossKind { Unknown, Element, Shockwave, Cyclone, Umbra, Gusts, Fall, Charge, Buster, Auto, Bowels }

// Because lists the earlier deaths without which this would not have happened.
internal sealed record Cause(Finding Finding, IReadOnlyList<Loss> Losses, IReadOnlyList<Loss> Because);

// One death: T is when the player really died, Blow the hit that did it (null after a fall).
internal sealed record Loss(Member Who, Death Death, double T, LossKind Kind, Hit? Blow)
{
    // The log reports a death this long after the statuses drop.
    private const double ReportDelay = 2.0;
    private const float Edge = 19f;
    private const uint StrayGusts = 0xBAF7;

    public static Loss Of(Pull pull, Death death)
    {
        var who = pull.Get(death.Victim)!;
        var t = death.T - ReportDelay;
        var hits = pull.Hits.Where(h => h.Target == who.Id && !Pull.IsPlayer(h.Source) && h.Kind != HitKind.Heal && h.Damage > 0 && h.T >= t - 2.3 && h.T <= t + 0.2).ToList();
        var autos = hits.Where(h => IsAuto(h.Action)).ToList();
        var sums = hits.Except(autos).GroupBy(h => h.Action)
            .Select(g => (Blow: g.MaxBy(h => h.Damage)!, Share: g.Sum(h => (double)h.Damage) / Math.Max(1, g.Max(h => h.HpBefore)))).OrderByDescending(x => x.Share).ToList();
        var auto = autos.FirstOrDefault(h => h.Damage >= h.HpBefore);

        var blow = sums.FirstOrDefault(x => x.Share >= 1).Blow
                   ?? (auto != null && !(who.IsTank && sums is [{ Share: > 0.8 }, ..]) ? auto : null)
                   ?? sums.FirstOrDefault(x => x.Share > 0.8).Blow;
        if (blow == null && pull.TrackOf(who.Id, t - 1.5, death.T + 0.5).Any(p => p.At.Length() > Edge)) return new(who, death, t, LossKind.Fall, null);
        return new(who, death, t, KindOf(blow, pull, who), blow);
    }

    public static bool IsAuto(uint action) => action is ActionId.ExdeathAutoAttack or ActionId.ChaosAutoAttack;

    private static LossKind KindOf(Hit? blow, Pull pull, Member who) => blow?.Action switch
    {
        ActionId.StrayFlames or ActionId.StraySpray or ActionId.Inferno or ActionId.Tsunami => LossKind.Element,
        ActionId.Shockwave => LossKind.Shockwave,
        ActionId.Cyclone => LossKind.Cyclone,
        StrayGusts => LossKind.Gusts,
        UmadConstants.ActionId.UmbraSmash => LossKind.Umbra,
        UmadConstants.ActionId.UltimaBlaster when pull.HitsOf(UmadConstants.ActionId.UmbraSmash, blow.T - 4, blow.T).Any(h => h.Target == who.Id && h.Damage > h.MaxHp / 3) => LossKind.Umbra,
        UmadConstants.ActionId.UltimaBlasterCharge => LossKind.Charge,
        ActionId.ThunderIIIBuster => LossKind.Buster,
        ActionId.BowelsOfAgony => LossKind.Bowels,
        { } a when IsAuto(a) => LossKind.Auto,
        _ => LossKind.Unknown,
    };
}

internal static class Facts
{
    private static readonly HashSet<uint> Mitigation =
    [
        0x12B, 0x798, 0x751, 0x129, 0xA31, 0xA3A, 0xB7A, 0x552, 0x78E, 0x766, 0xA35, 0x77D, 0xF3F, 0xA93, 0xD25, 0xBBB, 0x4A7, 0x4C2, 0x351, 0x781,
        0x49A, 0xA72, 0xA2F, 0xA7A, 0xA34, 0x2EA, 0x13D, 0x496, 0x72F, 0xA94, 0xEFB, 0x4D, 0x722, 0xEF6, 0xEF5, 0xA96, 0x5B1, 0x79F, 0xA3B, 0x740,
        0x32A, 0x32B, 0x52, 0xCB7, 0xA30, 0xA8E, 0xF08, 0xA76, 0x57, 0x4A, 0xA9D, 0xC4, 0xA7B, 0x728, 0x2EB, 0x730, 0x72A, 0x72C, 0xEFE, 0x199, 0xEF8,
    ];

    public static IReadOnlyList<string> MitigationOn(Pull pull, uint member, double t)
        => pull.Statuses.Where(s => s.Target == member && Mitigation.Contains(s.Status) && s.ActiveAt(t)).Select(s => s.Name).Distinct().ToList();

    public static string MitigationText(Pull pull, uint member, double t)
        => MitigationOn(pull, member, t) is { Count: > 0 } up ? $"with {Join(up)} up" : "with no mitigation or shield up";

    public static string Join(IEnumerable<string> parts)
    {
        var list = parts.ToList();
        return list.Count < 2 ? string.Concat(list) : $"{string.Join(", ", list.Take(list.Count - 1))} and {list[^1]}";
    }

    public static string Names(IEnumerable<Member> members) => Join(members.Select(m => m.Name).Distinct());
    public static string Names(IEnumerable<Loss> losses) => Names(losses.Select(l => l.Who));
    public static string Thousands(int damage) => FormattableString.Invariant($"{damage / 1000}k");

    public static List<Loss> StillDead(Pull pull, IEnumerable<Loss> losses, double t, Func<Member, bool> who)
        => losses.Where(l => l.T < t && who(l.Who)).GroupBy(l => l.Who).Select(g => g.MaxBy(l => l.T)!).Where(l => Down(pull, l, t)).ToList();

    public static bool Down(Pull pull, Loss loss, double t) => t > loss.T && (t < loss.Death.T || pull.IsDead(loss.Who.Id, t));
    // Fresh off a raise nobody is expected to be in place.
    public static bool JustRaised(IEnumerable<Loss> losses, Member who, double t) => losses.Any(l => l.Who == who && l.T < t && l.Death.T > t - 20);

    public static Vector2? Where(Pull pull, Member member, double t) => pull.At(member.Id, t) is { Age: < 1.5 } s ? s.At : null;
}
