using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.DmuNative.Trine;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Which triangles burst when. Waves holds up to three sets, in order.
public sealed record TrineWaves(double Start, IReadOnlyList<(double T, IReadOnlyList<TrineTriangle> Triangles)> Waves)
{
    private static readonly TrineTriangle[] All = [.. DmuTrineLayout.Outer, DmuTrineLayout.Centre(true), DmuTrineLayout.Centre(false)];

    public static TrineWaves? Read(Pull pull)
    {
        if (pull.Casts.FirstOrDefault(c => c.Action == ActionId.Trine) is not { } cast) return null;
        var bursts = pull.HitsOf(ActionId.TrineBurst, cast.T, cast.T + 25).GroupBy(h => (h.Source, h.Seq)).Select(g => g.First()).OrderBy(h => h.T).ToList();
        var waves = new List<(double, IReadOnlyList<TrineTriangle>)>();
        while (bursts.Count > 0)
        {
            var wave = bursts.TakeWhile(h => h.T < bursts[0].T + 1).ToList();
            bursts.RemoveRange(0, wave.Count);
            var corners = wave.Select(h => Landing(pull, h)).ToList();
            waves.Add((wave[0].T, Match(corners, wave.Count / 3) ?? []));
        }
        // The first set is what the other two leave of the outer ring.
        if (waves.Count == 3 && waves[0].Item2.Count == 0 && waves[1].Item2.Count == 1 && waves[2].Item2.Count == 3)
            waves[0] = (waves[0].Item1, DmuTrineLayout.Outer.Except(waves[1].Item2).Except(waves[2].Item2).ToList());
        return new(cast.T, waves);
    }

    // The burst's own line still carries the helper's previous spot; it was moved a moment before.
    private static Vector2 Landing(Pull pull, Hit burst)
        => pull.TrackOf(burst.Source, burst.T - 0.4, burst.T - 0.005) is { Count: > 0 } track ? track[^1].At : burst.SourceAt ?? default;

    private static IReadOnlyList<TrineTriangle>? Match(List<Vector2> corners, int count)
    {
        IEnumerable<List<TrineTriangle>> Pick(int from, int left) => left == 0 ? [[]]
            : Enumerable.Range(from, All.Length - from).SelectMany(i => Pick(i + 1, left - 1).Select(rest => (List<TrineTriangle>)[All[i], .. rest]));
        return Pick(0, count).FirstOrDefault(set =>
        {
            var open = set.SelectMany(t => t.Corners).ToList();
            foreach (var corner in corners)
            {
                var at = open.FindIndex(c => Vector2.Distance(c, corner) < 0.3f);
                if (at < 0) return false;
                open.RemoveAt(at);
            }
            return open.Count == 0;
        });
    }
}
