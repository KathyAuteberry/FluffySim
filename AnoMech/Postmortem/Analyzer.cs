using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Norms;

namespace AnoMech.Postmortem;

public static class Analyzer
{
    public static readonly IReadOnlyList<IMechanicCheck> Checks = Discover();

    public static bool Follows(uint territory) => NormSet.Covers(territory) || Checks.Any(c => c.Territory == territory);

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
        var norms = NormSet.For(pull.Territory);
        var odd = norms == null ? [] : NormCheck.Deviations(PullDigest.Of(pull), norms).ToList();
        if (odd.Count > 0)
        {
            var known = findings.ToList();
            findings.AddRange(NormCheck.Check(pull, odd).Where(f => !known.Any(k => Explains(k, f))));
        }
        var verdict = Judge.Decide(pull, findings);
        return verdict with { FirstDeathReason = DeathCause.First(pull, verdict.FirstDeath, odd, norms) };
    }

    // Around a mistake a check has recognised, and until its consequences end, odd counts are that same mistake again.
    private static bool Explains(Finding known, Finding odd)
        => odd.T >= known.T - 3 && odd.T <= (known.Confidence >= Confidence.Likely ? Math.Max(known.Until, known.T + 3) : known.T + 3);

    private static List<IMechanicCheck> Discover() => typeof(Analyzer).Assembly.GetTypes()
        .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IMechanicCheck)))
        .OrderBy(t => t.FullName, StringComparer.Ordinal)
        .Select(t => (IMechanicCheck)Activator.CreateInstance(t)!).ToList();
}
