using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem;

public static class Analyzer
{
    public static readonly IReadOnlyList<IMechanicCheck> Checks = Discover();

    public static bool Follows(uint territory) => Checks.Any(c => c.Territory == territory);

    public static Verdict Run(Pull pull, Func<Type, string?>? strategy = null, Action<IMechanicCheck, Exception>? failed = null)
    {
        var checks = Checks.Where(c => c.Territory == pull.Territory).ToList();
        SeatResolver.Resolve(pull, checks.SelectMany(c => c.SeatHints(pull)).ToList());
        var ctx = new PullContext(pull, strategy ?? (_ => null));
        var findings = new List<Finding>();
        foreach (var check in checks)
            try { findings.AddRange(check.Check(ctx)); }
            // One mechanic's bug must not cost the player the rest of the report.
            catch (Exception e) when (failed != null) { failed(check, e); }
        return Judge.Decide(pull, findings);
    }

    private static List<IMechanicCheck> Discover() => typeof(Analyzer).Assembly.GetTypes()
        .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IMechanicCheck)))
        .OrderBy(t => t.FullName, StringComparer.Ordinal)
        .Select(t => (IMechanicCheck)Activator.CreateInstance(t)!).ToList();
}
