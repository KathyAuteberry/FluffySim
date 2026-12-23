using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Four tethers one after another, the odd ones on one side of the boss and the even ones on the
// other. Fire is one cone from the tethered player at whoever is closest, shared by the four on
// that side. Lightning is a cone at each of the three closest, and nobody may be in two.
public sealed class FruFallOfFaithCheck : IMechanicCheck
{
    private const string Mechanic = "Fall of Faith";
    internal const uint FireCone = 40156;
    private const uint LightningCone = 40143, Prey = 1051;
    private const float FireHalfAngle = 45f, Between = 2f, InPlace = 25, OutOf = 45, Leaning = 20;
    private const double DiesNext = 8;
    // How far from the boss tethered players stand, and what nobody with a clean lightning tether stands inside of.
    private const float UsualOut = 5, LeastOut = 2.9f, MostOut = 6.5f;

    public uint Territory => FruLog.Territory;

    private sealed record Wave(int Order, double T, bool Fire, Member Holder, List<List<Hit>> Cones, List<(Member Who, Vector2 At)> Side, List<Member> Across)
    {
        public List<uint> Later { get; init; } = [];
        // Somebody was so close to the middle that they could count for either side.
        public bool Unclear { get; init; }
    }

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var cones = FruLog.Waves(pull, 1.2, 85, 130, LightningCone, FireCone);
        if (cones.Count == 0) yield break;
        var holders = Holders(pull, cones);
        if (holders.Count != 4) yield break;
        for (var i = 0; i < Math.Min(4, cones.Count); i++)
        {
            var t = cones[i][0][0].T;
            if (!FruLog.Counts(pull, t) || Read(pull, i, t, cones[i], holders[i]) is not { } wave) yield break;
            if (wave.Cones.All(c => c.Count == (wave.Fire ? 4 : 1))) continue;
            wave = wave with { Later = i + 1 < cones.Count ? DiedNext(pull, wave, cones[i + 1]) : [] };
            if ((WalkedIn(pull, wave, holders) ?? Uneven(pull, wave, holders) ?? (wave.Fire ? OutsideFire(pull, wave) : SharedLightning(pull, wave))) is not { } found) continue;
            yield return wave.Later.Count > 0 ? found with { Until = wave.T + DiesNext } : found;
            yield break;
        }
    }

    private static Wave? Read(Pull pull, int order, double t, List<List<Hit>> cones, Member holder)
    {
        if (P1Log.At(pull, holder.Id, t) is not { } at || at.Length() < 1) return null;
        var spots = pull.Party.Where(m => m != holder).Select(m => (Who: m, At: P1Log.At(pull, m.Id, t) ?? Vector2.Zero)).ToList();
        var outward = Vector2.Normalize(at);
        (List<(Member Who, Vector2 At)>, List<Member>) Split(float between)
            => (spots.Where(s => Vector2.Dot(s.At, outward) > between).ToList(), spots.Where(s => Vector2.Dot(s.At, outward) < -between).Select(s => s.Who).ToList());
        var (side, across) = Split(Between);
        // Somebody near the middle still belongs to the half they stand in.
        var unclear = side.Count != 3 && side.Count + across.Count < 7;
        if (unclear) (side, across) = Split(0);
        return new(order, t, cones[0][0].Action == FireCone, holder, cones, side, across) { Unclear = unclear };
    }

    // Every cone leaves a vulnerability, so whoever got the other side's dies to their own.
    private static List<uint> DiedNext(Pull pull, Wave wave, List<List<Hit>> next)
    {
        var hit = wave.Cones.SelectMany(c => c).Select(h => h.Target).ToHashSet();
        return P1Log.KilledBy(pull, next.SelectMany(c => c).Where(h => hit.Contains(h.Target)));
    }

    // Someone from the other group who comes over takes the place of one of the closest, and the cone aimed at them goes back through their own group.
    private static Finding? WalkedIn(Pull pull, Wave wave, List<Member> holders)
    {
        if (P1Log.At(pull, wave.Holder.Id, wave.T) is not { } origin) return null;
        var outward = Vector2.Normalize(origin);
        var ranked = pull.Party.Where(m => m != wave.Holder).Select(m => (Who: m, At: P1Log.At(pull, m.Id, wave.T) ?? new Vector2(99))).OrderBy(x => Vector2.Distance(x.At, origin)).ToList();
        var aimed = wave.Fire ? 1 : 3;
        bool CameOver(Member m) => holders.IndexOf(m) is var i && (i < 0 || i % 2 != wave.Order % 2)
                                   && P1Log.At(pull, m.Id, wave.T - 2) is { } before && Vector2.Dot(before, outward) < -Between;
        var stray = ranked.Take(aimed).Where(x => CameOver(x.Who)).ToList();
        if (stray.Count != 1) return null;
        var own = ranked.Where(x => x.Who != stray[0].Who && Vector2.Dot(x.At, outward) > 0 && !CameOver(x.Who)).ToList();
        if (own.Count != 3 || wave.Cones.FirstOrDefault(c => c.Any(h => h.Target == stray[0].Who.Id)) is not { } cone) return null;
        float Far(Vector2 at) => Vector2.Distance(at, origin);
        // Measured from where the tethered player usually stands.
        var usual = outward * UsualOut;
        var tooNear = !wave.Fire && origin.Length() < LeastOut && own.Take(aimed).All(x => Vector2.Distance(x.At, usual) < Vector2.Distance(stray[0].At, usual));
        return FruLog.Report(pull, wave.T, Mechanic, $"{stray[0].Who.Name} came over from the other group and was {(wave.Fire ? "" : "one of the three ")}closest to {wave.Holder.Name}, so a {(wave.Fire ? "fire" : "lightning")} cone went through the other group",
            $"Until tether {wave.Order + 1} is done, only the four on its side stay near it.{(tooNear ? $" {wave.Holder.Name} also stood only {P1Log.Yalms(origin.Length())} from the middle instead of about {UsualOut:0}y, which let that happen." : "")}",
            cone, [stray[0].Who], Confidence.Certain, failed: true, alsoKilled: wave.Later) is { } found
            ? found with { Evidence = [new(wave.T, $"{stray[0].Who.Name} was {P1Log.Yalms(Far(stray[0].At))} from {wave.Holder.Name}; {P1Log.Names(own.Select(x => x.Who))}, who belonged there, were {string.Join(", ", own.Select(x => P1Log.Yalms(Far(x.At))))} away.")] } : null;
    }

    private static Finding? Uneven(Pull pull, Wave wave, List<Member> holders)
    {
        var here = wave.Side.Select(s => s.Who).Append(wave.Holder).ToList();
        if (here.Count == 4) return null;
        var hits = wave.Cones.SelectMany(c => c);
        var wrong = Misplaced(pull, here, wave.Across, wave.Order % 2, holders);
        var place = wave.Unclear ? $"The two sides were not four and four for tether {wave.Order + 1}" : here.Count + wave.Across.Count == 8
            ? $"{Math.Max(here.Count, wave.Across.Count)} players stood on one side and {Math.Min(here.Count, wave.Across.Count)} on the other"
            : $"{(here.Count < 4 ? "Only " : "")}{here.Count} players stood on the side of tether {wave.Order + 1}";
        const string rule = "Tethers 1 and 3 go to one side and 2 and 4 to the other; of the rest, the first two in the order healers, tanks, melee, ranged join the first side.";
        var either = wrong.Count == 2 && !holders.Contains(wrong[0]);
        return FruLog.Report(pull, wave.T, Mechanic,
            either ? $"{P1Log.Names(wrong)} were on the same side, and one of them belonged on the other" : wrong.Count > 0 ? $"{P1Log.Names(wrong)} {P1Log.Were(wrong)} on the wrong side" : place,
            wrong.Count > 0 ? $"{place}. {rule}" : "Every side needs four: two of the tethered players and two others. Nobody is named, because more than one of them could have been the one to move.",
            hits, wrong, wrong.Count > 0 && wrong.All(holders.Contains) ? Confidence.Certain : Confidence.Likely, failed: true, alsoKilled: wave.Later);
    }

    // Nearly every party fills the sides in the same order. Within a role the log can't tell who goes first.
    private static List<Member> Misplaced(Pull pull, List<Member> here, List<Member> across, int side, List<Member> holders)
    {
        var (first, second) = side == 0 ? (here, across) : (across, here);
        var tethered = holders.Where((h, i) => (i % 2 == 0 ? second : first).Contains(h)).ToList();
        if (tethered.Count > 0) return tethered;
        var free = pull.Party.Where(m => !holders.Contains(m)).OrderBy(Rank).ToList();
        var stray = free.Where((m, i) => i < 2 ? second.Contains(m) : first.Contains(m)).ToList();
        if (stray.Count != 1) return [];
        // When the two sides are split inside one role, either of the two may have been the one to move.
        return Rank(free[1]) == Rank(free[2]) && Rank(stray[0]) == Rank(free[1]) ? free.Where(m => Rank(m) == Rank(stray[0])).ToList() : stray;
    }

    private static int Rank(Member m) => m.IsHealer ? 0 : m.IsTank ? 1 : m.IsMelee ? 2 : 3;

    private static Finding? OutsideFire(Pull pull, Wave wave)
    {
        var cone = wave.Cones[0];
        if (P1Log.At(pull, wave.Holder.Id, wave.T) is not { } origin) return null;
        // The cone goes at the closest player; the four belong in one line behind each other.
        var closest = wave.Side.MinBy(s => Vector2.Distance(s.At, origin));
        if (cone.Any(h => wave.Across.Any(m => m.Id == h.Target)))
        {
            var beside = FruLog.Degrees(closest.At - origin, origin) > FireHalfAngle;
            return FruLog.Report(pull, wave.T, Mechanic, beside
                    ? $"{closest.Who.Name} was closest to {wave.Holder.Name} and not behind them, so the fire cone went through the other group"
                    : $"The fire cone on tether {wave.Order + 1} went through the other group",
                "The cone goes from the tethered player at whoever is closest. Everyone on that side stands behind them, away from the boss.",
                cone, beside ? [closest.Who] : [], Confidence.Likely, failed: true, alsoKilled: wave.Later);
        }
        var hit = cone.Select(h => h.Target).ToHashSet();
        var missed = wave.Side.Where(s => !hit.Contains(s.Who.Id)).ToList();
        if (missed.Count == 0) return null;
        var off = OffLine(wave, origin, missed);
        return FruLog.Report(pull, wave.T, Mechanic, off.Contains(closest.Who)
                ? $"{P1Log.Names(off)} stood beside {wave.Holder.Name} and not behind them, so only {cone.Count} were in the fire cone"
                : $"The fire cone on tether {wave.Order + 1} missed {P1Log.Names(missed.Select(m => m.Who))}, so only {cone.Count} shared it",
            $"The cone goes from {wave.Holder.Name} at the closest player, who was {closest.Who.Name}. All three others stand in one line behind {wave.Holder.Name}, away from the boss.",
            cone, off, Confidence.Likely, failed: true, alsoKilled: wave.Later);
    }

    private static List<Member> OffLine(Wave wave, Vector2 origin, List<(Member Who, Vector2 At)> missed)
    {
        var off = missed.Append(wave.Side.MinBy(s => Vector2.Distance(s.At, origin))).Where(s => FruLog.Degrees(s.At - origin, origin) > FireHalfAngle).Select(s => s.Who).Distinct().ToList();
        return off.Count > 0 ? off : missed.Select(m => m.Who).ToList();
    }

    // Who made the fire cone at t a player short.
    internal static List<Member> OffFire(Pull pull, double t)
    {
        var cones = FruLog.Waves(pull, 1.2, 85, 130, LightningCone, FireCone);
        var holders = Holders(pull, cones);
        var i = cones.FindIndex(c => Math.Abs(c[0][0].T - t) < 0.5);
        if (holders.Count != 4 || i is < 0 or > 3 || Read(pull, i, cones[i][0][0].T, cones[i], holders[i]) is not { Fire: true } wave || P1Log.At(pull, wave.Holder.Id, t) is not { } origin) return [];
        if (wave.Side.Count != 3) return Misplaced(pull, wave.Side.Select(s => s.Who).Append(wave.Holder).ToList(), wave.Across, i % 2, holders);
        var hit = wave.Cones[0].Select(h => h.Target).ToHashSet();
        var missed = wave.Side.Where(s => !hit.Contains(s.Who.Id)).ToList();
        return missed.Count == 0 ? [] : OffLine(wave, origin, missed);
    }

    private static List<Member> Holders(Pull pull, List<List<List<Hit>>> cones)
        => cones.Count == 0 ? [] : pull.Statuses.Where(s => s.Status == Prey && s.Gained > cones[0][0][0].T - 16 && s.Gained < cones[0][0][0].T).OrderBy(s => s.Gained)
            .Select(s => pull.Get(s.Target)).OfType<Member>().Distinct().ToList();

    private static bool Inward(Vector2 at, Vector2 origin) => Vector2.Dot(at - origin, Vector2.Normalize(origin)) < -0.3f;

    // The three belong north, south and outside of the tethered player. With each given the place that suits all
    // three best, the one of the two who isn't in theirs while the other is. Both squarely in one place leaves it open who belonged there.
    private static Member? OutOfPlace(Wave wave, Vector2 origin, List<Member> close)
    {
        if (wave.Side.Count != 3) return null;
        Vector2[] places = [new(0, -1), new(0, 1), new(MathF.Sign(origin.X), 0)];
        float Off(int player, int place) => FruLog.Degrees(wave.Side[player].At - origin, places[place]);
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        var best = orders.MinBy(o => Off(0, o[0]) + Off(1, o[1]) + Off(2, o[2]))!;
        var pair = Enumerable.Range(0, 3).Where(i => close.Contains(wave.Side[i].Who)).Select(i => (Player: i, Place: best[i], Off: Off(i, best[i]))).OrderBy(x => x.Off).ToList();
        return pair is [var kept, var lost] && kept.Off < InPlace && lost.Off > OutOf && Off(lost.Player, kept.Place) > Leaning ? wave.Side[lost.Player].Who : null;
    }

    private static Finding? SharedLightning(Pull pull, Wave wave)
    {
        var shared = wave.Cones.Where(c => c.Count > 1).ToList();
        if (P1Log.At(pull, wave.Holder.Id, wave.T) is not { } origin) return null;
        var through = wave.Cones.Where(c => c.Any(h => wave.Across.Any(m => m.Id == h.Target))).ToList();
        if (through.Count > 0)
        {
            // Whoever a cone was aimed at turned it into the other group.
            var hits = through.SelectMany(c => c).ToList();
            var aimed = through.Select(c => wave.Side.Where(s => c.Any(h => h.Target == s.Who.Id)).ToList())
                .SelectMany(near => near.Count == 1 ? near : near.Where(s => Inward(s.At, origin))).Select(s => s.Who).Distinct().ToList();
            // Somebody who would have been beside or behind a holder in the usual place is only inside of one too far out.
            if (aimed.Count > 0 && origin.Length() > MostOut && Vector2.Normalize(origin) * UsualOut is var usual && wave.Side.Where(s => aimed.Contains(s.Who)).All(s => !Inward(s.At, usual)))
                return FruLog.Report(pull, wave.T, Mechanic, $"{wave.Holder.Name} stood too far out, which left {P1Log.Names(aimed)} on the inside, and a lightning cone went through the other group",
                    $"{wave.Holder.Name} was {P1Log.Yalms(origin.Length())} from the middle instead of about {UsualOut:0}y.", hits, [wave.Holder], Confidence.Likely, alsoKilled: wave.Later);
            return FruLog.Report(pull, wave.T, Mechanic, aimed.Count > 0
                    ? $"{P1Log.Names(aimed)} stood on the inside of {wave.Holder.Name}, so a lightning cone went through the other group"
                    : $"A lightning cone from {wave.Holder.Name} went through the other group",
                "The three who take the cones stand to the north, the south and the outside of the tethered player, never towards the boss.",
                hits, aimed, aimed.Count > 0 ? Confidence.Certain : Confidence.Likely, alsoKilled: wave.Later);
        }
        if (shared.Count == 0) return null;
        var close = P1Log.Members(pull, shared.SelectMany(c => c).Select(h => h.Target));
        if (close.Count == 2 && OutOfPlace(wave, origin, close) is { } lost)
            return FruLog.Report(pull, wave.T, Mechanic, $"{lost.Name} stood on the same side of {wave.Holder.Name} as {close.First(m => m != lost).Name}, so the lightning cones on tether {wave.Order + 1} overlapped",
                $"One cone goes at each of the three closest to {wave.Holder.Name}: one stands to the north, one to the south and one behind them.", shared.SelectMany(c => c), [lost], Confidence.Likely, alsoKilled: wave.Later);
        return FruLog.Report(pull, wave.T, Mechanic, $"{P1Log.Names(close)} stood too close together, so the lightning cones on tether {wave.Order + 1} overlapped",
            $"One cone goes at each of the three closest to {wave.Holder.Name}; they need to stand on different sides of them.{(close.Count == 2 ? " The log doesn't show which of the two belonged elsewhere." : "")}", shared.SelectMany(c => c), close,
            close.Count == 2 ? Confidence.Certain : Confidence.Likely, alsoKilled: wave.Later);
    }
}
