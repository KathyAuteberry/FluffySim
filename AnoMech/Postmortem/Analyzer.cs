using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Norms;

namespace AnoMech.Postmortem;

public static class Analyzer
{
    public static readonly IReadOnlyList<IMechanicCheck> Checks = Discover();

    public static bool Follows(uint territory) => NormSet.Covers(territory) || Checks.Any(c => c.Territory == territory);

    // `me` is the player whose seat the setup gives.
    public static Verdict Run(Pull pull, PartySetup? setup = null, uint me = 0, Action<IMechanicCheck, Exception>? failed = null)
    {
        pull.RecoversAtOnce = true;
        var early = Judge.Collapse(pull);
        pull.RecoversAtOnce = false;
        if (early != Judge.Collapse(pull))
        {
            pull.RecoversAtOnce = true;
            var verdict = Judged(pull, setup, me, failed);
            if (Judge.StandsAlone(verdict)) return verdict;
            pull.RecoversAtOnce = false;
        }
        return Judged(pull, setup, me, failed);
    }

    private static Verdict Judged(Pull pull, PartySetup? setup, uint me, Action<IMechanicCheck, Exception>? failed)
    {
        var checks = Checks.Where(c => c.Territory == pull.Territory).ToList();
        var ctx = Context(pull, setup, failed);
        // Before the other pass, whose seats are the ones to stay.
        var sure = ctx.StrategyIsGuess ? Findings(checks, new(pull, null, ctx.Trine) { OpeningShown = ctx.OpeningShown }, setup, me, (_, _) => { }) : null;
        var findings = Findings(checks, ctx, setup, me, failed);
        if (sure != null) findings = findings.ConvertAll(f => Doubted(f, sure, ctx));
        var norms = NormSet.For(pull.Territory);
        var odd = norms == null ? [] : NormCheck.Deviations(PullDigest.Of(pull), norms, ctx.Strategy).ToList();
        if (odd.Count > 0)
        {
            var known = findings.ToList();
            findings.AddRange(NormCheck.Check(pull, odd).Where(f => !known.Any(k => Explains(k, f))));
        }
        var alone = checks.SelectMany(c => c.TakenAlone(pull)).ToList();
        findings.RemoveAll(f => alone.Any(a => Math.Abs(f.T - a.T) < 1 && f.AtFault.Any(m => m == a.Who)));
        var verdict = Judge.Decide(pull, findings) with { TakenAlone = alone };
        var reason = DeathCause.First(pull, verdict.FirstDeath, odd, norms);
        // Jumping off as the enrage goes out isn't a restart.
        if (reason is { Kind: DeathKind.Enrage } && verdict.Cause?.Key == Judge.ResetKey) verdict = verdict with { Cause = null, Chain = [] };
        else verdict = Restarted(pull, verdict, reason);
        verdict = verdict with { FirstDeathReason = reason };
        return verdict with { Aftermath = Aftermath.Tell(verdict) };
    }

    private static List<Finding> Findings(List<IMechanicCheck> checks, PullContext ctx, PartySetup? setup, uint me, Action<IMechanicCheck, Exception>? failed)
    {
        var hints = new List<SeatHint>();
        foreach (var check in checks)
            try { hints.AddRange(check.SeatHints(ctx)); }
            catch (Exception e) when (failed != null) { failed(check, e); }
        SeatResolver.Resolve(ctx.Pull, hints, ctx.Pull.Get(me), setup?.Seat);
        var findings = new List<Finding>();
        foreach (var check in checks)
            try { findings.AddRange(check.Check(ctx)); }
            // One mechanic's bug must not cost the player the rest of the report.
            catch (Exception e) when (failed != null) { failed(check, e); }
        return findings;
    }

    // Whoever is named only because of the guess gets it said along with the name, and is never named as certain.
    private static Finding Doubted(Finding finding, List<Finding> sure, PullContext ctx)
    {
        if (finding.AtFault.Count == 0) return finding;
        var same = sure.Where(s => s.Mechanic == finding.Mechanic && s.T == finding.T
            && s.AtFault.Select(m => m.Id).ToHashSet().SetEquals(finding.AtFault.Select(m => m.Id))).ToList();
        if (same.Count == 0) finding = finding with { Summary = $"{finding.Summary} (assuming {Played(ctx)})" };
        return finding.Confidence == Confidence.Certain && same.All(s => s.Confidence != Confidence.Certain) ? finding with { Confidence = Confidence.Likely } : finding;
    }

    // Players know Mana's Dancing Mad strategy by its author.
    private static string? Played(PullContext ctx) => ctx is { Mana: true, Pull.Territory: 1363 } ? "Yan" : ctx.Strategy;

    public static PullContext Context(Pull pull, PartySetup? setup = null, Action<IMechanicCheck, Exception>? failed = null)
    {
        if (setup?.Strategy is { } given) return new(pull, given, setup.Trine);
        string? resembles = null;
        foreach (var check in Checks.Where(c => c.Territory == pull.Territory))
            try
            {
                if (check.Strategy(pull) is { } shown) return new(pull, shown, setup?.Trine);
                resembles ??= check.Resembles(pull);
            }
            catch (Exception e) when (failed != null) { failed(check, e); }
        // Where the pull fits several strategies, the one last practised is the likeliest of them.
        var guess = setup?.LastPicked ?? resembles;
        return new(pull, guess, setup?.Trine) { StrategyIsGuess = guess != null, OpeningShown = pull.Territory == 1363 && resembles != null };
    }

    // Jumping off together only says that something had gone wrong before.
    private static Verdict Restarted(Pull pull, Verdict verdict, DeathReason? reason)
    {
        var reset = verdict.Cause is { Key: Judge.ResetKey } found ? found : null;
        if (reset == null && (verdict.Cause != null || reason is not { Kind: DeathKind.GaveUp })) return verdict;
        var left = reset?.T ?? reason!.Death.T;
        return GivingUp.Explain(pull, left, reset?.Until ?? left + 15) is { } why ? verdict with { Cause = why, Chain = reset == null ? [why] : [why, reset] } : verdict;
    }

    // Around a mistake a check has recognised, and until its consequences end, odd counts are that same mistake again.
    private static bool Explains(Finding known, Finding odd)
        => odd.T >= known.T - 3 && odd.T <= (known.Confidence >= Confidence.Likely ? Math.Max(known.Until, known.T + 3) : known.T + 3);

    private static List<IMechanicCheck> Discover() => typeof(Analyzer).Assembly.GetTypes()
        .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IMechanicCheck)))
        .OrderBy(t => t.FullName, StringComparer.Ordinal)
        .Select(t => (IMechanicCheck)Activator.CreateInstance(t)!).ToList();
}
