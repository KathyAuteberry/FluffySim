using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Norms;

// Learns a NormSet from pulls. Only what the party walked away from counts as normal; what was
// followed by a death is counted apart, so that a count seen only before deaths stands out.
public sealed class NormBuilder(uint territory)
{
    private const double SafeAfter = 20, SteadyShare = 0.97, SteadySpread = 3;
    private const int FewestAnchors = 5;

    private readonly List<PullDigest> digests = [];
    private readonly Dictionary<(uint Action, bool Tank), List<int>> shares = [];

    public void Add(Pull pull)
    {
        if (pull.Territory != territory || pull.Outcome == Outcome.Left || pull.Party.Count < 8 || pull.Length < 15) return;
        var digest = PullDigest.Of(pull);
        var hits = PullDigest.EnemyHits(pull).Where(h => h.Damage > 0 && h.MaxHp > 0).ToLookup(h => h.Action);
        foreach (var volley in digest.Volleys.Where(v => !v.IsStatus && IsClean(digest, v)))
            foreach (var hit in hits[volley.Id].Where(h => PullDigest.SameMoment(volley.T, h.T)))
            {
                var key = (hit.Action, pull.Get(hit.Target)?.IsTank == true);
                if (!shares.TryGetValue(key, out var list)) shares[key] = list = [];
                list.Add((int)Math.Min(999, 100L * hit.Damage / hit.MaxHp));
            }
        digests.Add(digest);
        pull.Hits.Clear();
        pull.Tracks.Clear();
        pull.Health.Clear();
        pull.Statuses.Clear();
    }

    public NormSet Build()
    {
        var anchors = SteadyAnchors();
        var passed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var actions = new Dictionary<string, (int Clean, int Bad, uint Id, bool Status)>();
        var moments = new SortedDictionary<string, MomentNorm>(StringComparer.Ordinal);
        foreach (var digest in digests)
        {
            var aligned = NormSet.Align(digest, anchors).ToList();
            // The window a pull ended in was not seen to its end, so it says little about what never happens there.
            var last = aligned.Count == 0 ? "" : NormSet.AnchorOf(aligned[^1].Key);
            foreach (var window in aligned.GroupBy(a => NormSet.AnchorOf(a.Key)))
                passed[window.Key] = passed.GetValueOrDefault(window.Key) + (window.All(a => IsClean(digest, a.Volley)) && (window.Key != last || digest.Pull.Outcome == Outcome.Clear) ? 1 : 0);
            foreach (var (volley, key) in aligned)
            {
                if (!volley.AllUp) continue;
                var clean = IsClean(digest, volley);
                if (!clean && volley.NextDeath > volley.T + SafeAfter) continue;
                var action = NormSet.ActionKey(volley.Phase, volley.Id, volley.IsStatus);
                var (c, b, _, _) = actions.GetValueOrDefault(action);
                actions[action] = clean ? (c + 1, b, volley.Id, volley.IsStatus) : (c, b + 1, volley.Id, volley.IsStatus);
                if (!moments.TryGetValue(key, out var norm)) moments[key] = norm = new() { Resolves = new(), MostPerResolve = new(), Players = new(), NonTanks = new() };
                norm.Resolves!.Add(volley.Resolves, clean);
                norm.MostPerResolve!.Add(volley.MostPerResolve, clean);
                norm.Players!.Add(volley.Players, clean);
                norm.NonTanks!.Add(volley.NonTanks, clean);
            }
        }
        return new()
        {
            Territory = territory,
            Pulls = digests.Count,
            Anchors = passed,
            Actions = new(actions.ToDictionary(a => a.Key, a => new ActionNorm
            {
                Clean = a.Value.Clean, Bad = a.Value.Bad,
                TankShare = a.Value.Status ? null : Range(a.Value.Id, true), OtherShare = a.Value.Status ? null : Range(a.Value.Id, false),
            }), StringComparer.Ordinal),
            Moments = new(moments.Select(m => (m.Key, Norm: Useful(m.Value))).Where(m => m.Norm != null).ToDictionary(m => m.Key, m => m.Norm!), StringComparer.Ordinal),
        };
    }

    public static bool IsClean(PullDigest digest, Volley v) => v.AllUp && v.NextDeath > v.T + SafeAfter && (digest.Pull.Outcome == Outcome.Clear || v.T + SafeAfter < digest.End);

    // A tally that agrees with nothing can never call anything odd, so it is left out of the file.
    private static MomentNorm? Useful(MomentNorm norm)
    {
        var kept = new MomentNorm { Resolves = Keep(norm.Resolves), MostPerResolve = Keep(norm.MostPerResolve), Players = Keep(norm.Players), NonTanks = Keep(norm.NonTanks) };
        return kept is { Resolves: null, MostPerResolve: null, Players: null, NonTanks: null } ? null : kept;
        static Tally? Keep(Tally? t) => t!.Clean >= Learned.FewestSamples && t.Counts[t.Usual].Clean >= t.Clean * Learned.Agreement ? t : null;
    }

    private int[]? Range(uint action, bool tank)
    {
        if (!shares.TryGetValue((action, tank), out var list) || list.Count < 5) return null;
        list.Sort();
        return [list[list.Count / 2], list[(int)(list.Count * 0.95)]];
    }

    // Casts that every pull reaching that far showed at about the same time into the phase. Randomly
    // picked variants fail this and are aligned by the steady cast before them.
    private SortedSet<string> SteadyAnchors()
    {
        var times = new Dictionary<string, List<double>>();
        foreach (var digest in digests)
            foreach (var (t, phase, key) in NormSet.AnchorsOf(digest))
            {
                if (!times.TryGetValue(key, out var list)) times[key] = list = [];
                list.Add(t - digest.PhaseStarts[phase - 1]);
            }
        var steady = new List<(int Phase, double T, string Key)>();
        foreach (var (key, list) in times)
        {
            list.Sort();
            var median = list[list.Count / 2];
            var phase = int.Parse(key[..key.IndexOf('/')]);
            var reached = digests.Count(d => d.PhaseStarts.Count >= phase && d.PhaseEnd(phase) - d.PhaseStarts[phase - 1] > median + SteadySpread);
            var onTime = list.Count(t => Math.Abs(t - median) <= SteadySpread);
            if (reached >= FewestAnchors && onTime >= reached * SteadyShare && onTime >= list.Count * SteadyShare) steady.Add((phase, median, key));
        }
        // Of casts that start together only one may anchor, or their order would flip between pulls.
        var chosen = new SortedSet<string>(StringComparer.Ordinal);
        (int Phase, double T) last = default;
        foreach (var anchor in steady.OrderBy(a => a.Phase).ThenBy(a => Math.Round(a.T, 1)).ThenBy(a => a.Key, StringComparer.Ordinal))
        {
            if (anchor.Phase == last.Phase && anchor.T - last.T < 2) continue;
            chosen.Add(anchor.Key);
            last = (anchor.Phase, anchor.T);
        }
        return chosen;
    }
}
