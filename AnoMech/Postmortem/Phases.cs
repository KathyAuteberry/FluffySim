using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem;

// Which phase of its duty a moment belongs to. Each phase starts with the first cast or hit of one of
// its actions; a duty missing here just has no phases to group by.
public static class Phases
{
    private static readonly Dictionary<uint, (string Name, uint[] StartsWith)[]> Duties = new()
    {
        [1363] =
        [
            ("Phase 2", [0xC24C]),
            ("Phase 3", [Scenarios.DmuNative.DmuConstants.ActionId.BowelsOfAgony]),
        ],
        // Quadruple Slap, Hell's Judgment, Materialization and Fulgent Blade.
        [1238] = [("Phase 2", [40191]), ("Phase 3", [40265]), ("Phase 4", [40246]), ("Phase 5", [40306])],
    };

    public static string At(Pull pull, double t)
    {
        if (!Duties.TryGetValue(pull.Territory, out var phases)) return "";
        var name = "Phase 1";
        foreach (var (next, starts) in phases)
            if (pull.Casts.Any(c => c.T <= t && starts.Contains(c.Action)) || pull.Hits.Any(h => h.T <= t && starts.Contains(h.Action))) name = next;
        return name;
    }
}
