using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage1;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Four beams hit a row of eight; each leaves a tower where it struck. A beam makes its target
// vulnerable, so the towers are for the four players no beam touched.
public sealed class P1WaveCannonCheck : IMechanicCheck
{
    private const string Beams = "Wave Cannon", Towers = "Wave Cannon towers";

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var beams = P1Log.Resolves(pull, ActionId.WaveCannon, 38, 48).Where(r => r.Count > 0).ToList();
        if (beams.Count != 4 || !P1Log.FullParty(pull, beams[0][0].T) || !P1Log.StillOpen(pull, beams[0][0].T)) yield break;
        var soaks = pull.Resolves(ActionId.Explosion, 43, 50).Where(g => g.First().SourceAt != null)
            .Select(g => new Soak(g.First().T, g.First().SourceAt!.Value, g.Where(h => Pull.IsPlayer(h.Target)).ToList())).ToList();
        var beamed = beams.SelectMany(b => b).Select(h => h.Target).ToHashSet();

        var overlaps = beams.Where(b => b.Count > 1).ToList();
        foreach (var overlap in overlaps)
            if (Overlap(ctx, overlap, soaks) is { } found) yield return found;

        if (soaks.Count == 0 || !P1Log.StillOpen(pull, soaks[0].T)) yield break;
        if (overlaps.Count == 0)
            foreach (var found in Vulnerable(pull, beamed, soaks)) yield return found;
        if (P1Log.FullParty(pull, soaks[0].T))
            foreach (var found in Empty(ctx, beamed, soaks)) yield return found;
    }

    private sealed record Soak(double T, Vector2 At, List<Hit> Hits);

    private static Finding? Overlap(PullContext ctx, List<Hit> beam, List<Soak> soaks)
    {
        var pull = ctx.Pull;
        var t = beam[0].T;
        var side = pull.Get(beam[0].Target)?.IsSupport;
        // Whoever was clipped can't soak, and a beamed player who stays to do it for them dies as well.
        var towerDeaths = P1Log.KilledBy(pull, soaks.SelectMany(s => s.Hits).Where(TookItVulnerable)).Where(id => pull.Get(id)?.IsSupport == side).ToList();
        var killed = P1Log.KilledBy(pull, beam).Concat(towerDeaths).Distinct().ToList();
        if (killed.Count == 0) return null;
        var members = P1Log.Members(pull, beam.Select(h => h.Target));
        var atFault = ctx.YanOpening && members.All(m => m.Role != null) ? P1Log.MostOff(members.Select(m => (m, Room(pull, m, members, t))), 1.5f) : members;
        var others = members.Except(atFault).ToList();
        return new(t, Beams, others.Count == 0
            ? $"{P1Log.Names(atFault)} stood too close together, so one beam hit both"
            : $"{P1Log.Names(atFault)} stood too close to {P1Log.Names(others)}, so one beam hit both")
        {
            Detail = towerDeaths.Count > 0
                ? $"A beam makes everyone it hits vulnerable, so the tower afterwards killed {P1Log.Names(pull, towerDeaths)}. In the row, everyone needs a beam's width to themselves."
                : "In the row, everyone needs a beam's width to themselves.",
            AtFault = atFault, Victims = killed, Confidence = others.Count == 0 ? Confidence.Likely : Confidence.Certain, Until = t + 8,
            LeadsTo = [P1TrapCheck.FirstKey],
        };
    }

    // How much space a player left unused on the side away from the ones they overlapped.
    private static float Room(Pull pull, Member member, List<Member> overlapping, double t)
    {
        var row = DmuGravenImage1Ai.Line;
        var index = Array.FindIndex(row, l => l.Role == member.Role);
        var partner = Array.FindIndex(row, l => l.Role == overlapping.First(m => m != member).Role);
        var next = index + Math.Sign(index - partner);
        var mine = AcrossBeams(pull, member, t);
        // Supports keep to the west half and damage dealers to the east half.
        if (next < 0 || next >= row.Length) return 20f - MathF.Abs(mine);
        if (row[next].Role.IsDps() != row[index].Role.IsDps()) return MathF.Abs(mine);
        return pull.Get(row[next].Role) is { } neighbour ? MathF.Abs(AcrossBeams(pull, neighbour, t) - mine) : 0f;
    }

    // The beams fan out from the statue, so standing further south narrows the gap between two of them.
    private static float AcrossBeams(Pull pull, Member member, double t)
    {
        var at = P1Log.At(pull, member.Id, t) ?? Vector2.Zero;
        var depth = -Statues.WaveCannon.Position.Z;
        return at.X * depth / (depth + at.Y);
    }

    private static bool TookItVulnerable(Hit hit) => hit.Damage > hit.MaxHp * 2;

    private static IEnumerable<Finding> Vulnerable(Pull pull, HashSet<uint> beamed, List<Soak> soaks)
    {
        foreach (var hit in soaks.SelectMany(s => s.Hits).Where(h => (TookItVulnerable(h) || soaks.Count(s => s.Hits.Any(x => x.Target == h.Target)) > 1) && P1Log.Killed(pull, h)).DistinctBy(h => h.Target))
        {
            if (pull.Get(hit.Target) is not { } member) continue;
            yield return new(hit.T, Towers, beamed.Contains(member.Id)
                ? $"{member.Name} was still in a tower after being hit by a beam"
                : $"{member.Name} stood where two towers overlapped")
            {
                Detail = beamed.Contains(member.Id)
                    ? "A beam leaves its target vulnerable. They step out, and a player without a beam takes the tower."
                    : "One player can only take one tower, so they need to stand clear of the one next to it.",
                AtFault = [member], Victims = [member.Id], Confidence = beamed.Contains(member.Id) ? Confidence.Certain : Confidence.Likely, Until = hit.T + 4,
                LeadsTo = [P1TrapCheck.FirstKey],
            };
        }
    }

    private static IEnumerable<Finding> Empty(PullContext ctx, HashSet<uint> beamed, List<Soak> soaks)
    {
        var pull = ctx.Pull;
        var blast = pull.HitsOf(ActionId.UnmitigatedExplosion, 43, 52).FirstOrDefault(h => Pull.IsPlayer(h.Target));
        if (blast == null || !P1Log.WipedSoonAfter(pull, blast.T)) yield break;
        foreach (var empty in soaks.Where(s => s.Hits.Count == 0))
        {
            var support = empty.At.X < 0;
            var towers = soaks.Where(s => s.At.X < 0 == support).OrderBy(s => s.At.X).ToList();
            var free = pull.Party.Where(m => m.IsSupport == support && !beamed.Contains(m.Id) && m.Role != null)
                .OrderBy(m => Array.FindIndex(DmuGravenImage1Ai.Line, l => l.Role == m.Role)).ToList();
            var missing = ctx.YanOpening && towers.Count == 2 && free.Count == 2 ? free[towers.IndexOf(empty)] : null;
            // Four free players for four towers: with one tower empty and one of them in none, no strategy is needed.
            if (!ctx.YanOpening && soaks.Count(s => s.Hits.Count == 0) == 1 && pull.Party.Where(m => !beamed.Contains(m.Id) && !soaks.Any(s => s.Hits.Any(h => h.Target == m.Id))).ToList() is [var idle]) missing = idle;
            // Two free players may trade towers, so one who soaked the other tower alone is not the one missing.
            if (ctx.YanOpening && missing != null && Soaked(missing) && !Soaked(free.First(m => m != missing))) missing = free.First(m => m != missing);
            var where = missing != null && P1Log.At(pull, missing.Id, empty.T) is { } at ? $" {missing.Name} was {P1Log.Yalms(Vector2.Distance(at, empty.At))} away from it." : "";
            bool Soaked(Member m) => towers.Any(s => s.Hits.Any(h => h.Target == m.Id));
            yield return new(empty.T, Towers, missing != null ? $"{missing.Name} didn't take the tower at {P1Log.Place(empty.At)}" : $"Nobody took the tower at {P1Log.Place(empty.At)}")
            {
                Detail = $"An empty tower hits the whole party and leaves everyone with Damage Down.{where}",
                AtFault = missing != null ? [missing] : [], Victims = pull.Party.Select(m => m.Id).ToList(),
                Confidence = Confidence.Likely, Impact = Impact.Wipes, Until = empty.T + 10,
                LeadsTo = [P1TrapCheck.FirstKey],
            };
        }
    }
}
