using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Norms;

// One action resolving, over all its targets and simultaneous casters, or one status going out.
public sealed record Volley(double T, int Phase, uint Id, bool IsStatus, string Name, int Resolves, int MostPerResolve, int Players, int NonTanks, bool AllUp, double NextDeath);

public sealed record CastMark(double T, int Phase, uint Action);

// What the learned norms need from a pull, small enough to keep hundreds of pulls at once.
public sealed class PullDigest
{
    private const double SameVolley = 0.6, LongestVolley = 2, SameCast = 0.5;
    private const int BossHp = 8_000_000;

    public required Pull Pull { get; init; }
    public required IReadOnlyList<double> PhaseStarts { get; init; }
    public required IReadOnlyList<CastMark> Casts { get; init; }
    public required IReadOnlyList<Volley> Volleys { get; init; }
    public double End => Pull.WipeAt ?? Pull.Length;

    public double PhaseEnd(int phase) => phase < PhaseStarts.Count ? PhaseStarts[phase] : End;

    public static PullDigest Of(Pull pull)
    {
        var phases = Phases(pull);
        var up = new Attendance(pull);
        return new() { Pull = pull, PhaseStarts = phases, Casts = CastsOf(pull, phases), Volleys = HitVolleys(pull, phases, up).Concat(StatusVolleys(pull, phases, up)).OrderBy(v => v.T).ToList() };
    }

    // A phase starts when the party first hits a boss it has not fought yet; two bosses of one phase arrive together.
    private static List<double> Phases(Pull pull)
    {
        var starts = new List<double>();
        var seen = new HashSet<(string, int)>();
        foreach (var hit in pull.Hits)
        {
            if (hit.MaxHp < BossHp || !Pull.IsPlayer(hit.Source) || !pull.IsEnemy(hit.Target)) continue;
            if (!seen.Add((pull.NameOf(hit.Target), hit.MaxHp))) continue;
            if (starts.Count == 0 || hit.T - starts[^1] > 60) starts.Add(starts.Count == 0 ? 0 : hit.T);
        }
        if (starts.Count == 0) starts.Add(0);
        return starts;
    }

    private static int PhaseAt(List<double> starts, double t) => Math.Max(1, starts.Count(s => s <= t));

    private static List<CastMark> CastsOf(Pull pull, List<double> phases)
    {
        var marks = new List<CastMark>();
        var last = new Dictionary<uint, double>();
        foreach (var cast in pull.Casts.Where(c => pull.IsEnemy(c.Source)).OrderBy(c => c.T))
        {
            if (!last.TryGetValue(cast.Action, out var before) || cast.T - before > SameCast) marks.Add(new(cast.T, PhaseAt(phases, cast.T), cast.Action));
            last[cast.Action] = cast.T;
        }
        return marks;
    }

    private static IEnumerable<Volley> HitVolleys(Pull pull, List<double> phases, Attendance up)
    {
        foreach (var hits in Split(EnemyHits(pull), h => h.Action, h => h.T))
        {
            var struck = hits.Where(h => Pull.IsPlayer(h.Target)).ToList();
            var t = hits[0].T;
            yield return new(t, PhaseAt(phases, t), hits[0].Action, false, hits[0].Name, hits.Select(h => (h.Seq, h.Source)).Distinct().Count(),
                struck.GroupBy(h => (h.Seq, h.Source)).Select(g => g.Count()).DefaultIfEmpty(0).Max(), struck.Select(h => h.Target).Distinct().Count(),
                struck.Select(h => h.Target).Distinct().Count(id => pull.Get(id) is { IsTank: false }), up.AllUp(t - 0.1), up.NextDeath(t - 0.1));
        }
    }

    private static IEnumerable<Volley> StatusVolleys(Pull pull, List<double> phases, Attendance up)
    {
        foreach (var spans in Split(EnemyStatuses(pull), s => s.Status, s => s.Gained))
        {
            var t = spans[0].Gained;
            var players = spans.Select(s => s.Target).Distinct().ToList();
            yield return new(t, PhaseAt(phases, t), spans[0].Status, true, spans[0].Name, spans.Count, 1, players.Count,
                players.Count(id => pull.Get(id) is { IsTank: false }), up.AllUp(t - 1.1), up.NextDeath(t - 1.1));
        }
    }

    internal static IEnumerable<Hit> EnemyHits(Pull pull)
        => pull.Hits.Where(h => pull.IsEnemy(h.Source) && h.Kind != HitKind.Heal && (h.Target is 0 or 0xE0000000 || Pull.IsPlayer(h.Target)));

    // Vulnerabilities and Damage Down only repeat what the hit that gave them already says.
    internal static IEnumerable<StatusSpan> EnemyStatuses(Pull pull)
        => pull.Statuses.Where(s => pull.IsEnemy(s.Source) && Pull.IsPlayer(s.Target) && !GivingUp.IsDamageDown(s) && !DeathCause.IsVulnerability(s.Name));

    internal static bool SameMoment(double volley, double t) => t >= volley && t <= volley + LongestVolley;

    private static IEnumerable<List<TItem>> Split<TItem>(IEnumerable<TItem> items, Func<TItem, uint> id, Func<TItem, double> time)
    {
        foreach (var group in items.GroupBy(id))
        {
            List<TItem>? volley = null;
            foreach (var item in group.OrderBy(time))
            {
                if (volley != null && (time(item) - time(volley[^1]) > SameVolley || time(item) - time(volley[0]) > LongestVolley))
                {
                    yield return volley;
                    volley = null;
                }
                (volley ??= []).Add(item);
            }
            if (volley != null) yield return volley;
        }
    }

    // Pull.IsDead walks every hit; this asks it once per death.
    private sealed class Attendance
    {
        private readonly List<(double From, double To)> missing = [];
        private readonly List<double> deaths;

        public Attendance(Pull pull)
        {
            deaths = pull.Deaths.Where(d => pull.Get(d.Victim) != null).Select(d => d.T).Order().ToList();
            foreach (var death in pull.Deaths.Where(d => pull.Get(d.Victim) != null))
                missing.Add((death.T, pull.Hits.FirstOrDefault(h => h.T > death.T + 1.5 && (h.Source == death.Victim || (h.Target == death.Victim && h.HpBefore > 0)))?.T ?? double.MaxValue));
        }

        public bool AllUp(double t) => !missing.Any(m => t >= m.From && t < m.To);
        public double NextDeath(double t) => deaths.FirstOrDefault(d => d >= t, double.MaxValue);
    }
}
