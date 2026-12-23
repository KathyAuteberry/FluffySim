using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Fru;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem;

// What became of a party that never recovered from its first mistake.
public static class Aftermath
{
    // Sooner than this the wipe needs no explaining.
    private const double Later = 15;
    private const double SameMoment = 3, LongCast = 3, CastBefore = 10, AsItLands = 1.5;
    private const int MostSteps = 2, Half = 4;

    public static string Tell(Verdict v)
    {
        var pull = v.Pull;
        if (pull.Outcome != Outcome.Wipe || v.Cause is not { Key: not Judge.ResetKey } cause || v.FirstDeath is not { } first || IsEnrage(pull, cause) || v.Chain.Any(f => f != cause && f.Key != Judge.ResetKey)) return "";
        var moments = new List<List<(Death Death, double Fatal, string Attack)>>();
        foreach (var (death, fatal) in Judge.InOrder(pull).Where(x => x.Death.T >= first.T - 0.05))
        {
            if (DeathCause.Fatal(pull, death).Hit is not { } hit || !pull.IsEnemy(hit.Source)) continue;
            if (moments.Count > 0 && fatal - moments[^1][0].Fatal < SameMoment) moments[^1].Add((death, fatal, DeathCause.Attack(pull, hit)));
            else moments.Add([(death, fatal, DeathCause.Attack(pull, hit))]);
        }
        // With half the party gone the pull was already over.
        while (moments.Count > 1 && Up(pull, moments[^1][0].Fatal - 0.1) < Half) moments.RemoveAt(moments.Count - 1);
        if (moments.Count < 2 || moments[^1][0].Fatal - moments[0][0].Fatal < Later || !moments[0].Any(x => cause.Victims.Contains(x.Death.Victim))) return "";

        var end = moments[^1][0];
        if (Ending(pull, moments[^2][^1].Fatal, end.Fatal, end.Attack, DeathCause.Fatal(pull, end.Death).Hit!.SourceName) is not { } ending) return "";
        var between = moments.Skip(1).SkipLast(1).ToList();
        var steps = between.Count > MostSteps ? [$"{between.Sum(m => m.Count)} more deaths followed"] : between.Select(m => Step(v, m)).ToList();
        steps.Add(ending);
        return $"It never recovered: {(steps.Count == 1 ? steps[0] : $"{string.Join(", ", steps.SkipLast(1))}{(steps.Count > 2 ? "," : "")} and {steps[^1]}")}.";
    }

    // An enrage explains itself, and the deaths before it only say what it cost.
    private static bool IsEnrage(Pull pull, Finding cause) => pull.Casts.Any(c => IsEnrage(c) && Math.Abs(c.T - cause.T) < 0.1);

    private static bool IsEnrage(Cast cast) => FruEnrageCheck.IsEnrage(cast.Action) || cast.Action is ActionId.KefkaEnrage or ActionId.LightOfJudgmentEnrage;

    private static string Step(Verdict v, List<(Death Death, double Fatal, string Attack)> moment)
    {
        var at = ReportText.Clock(moment[0].Fatal);
        if (moment.Count == 1 && v.TakenAlone.FirstOrDefault(a => a.Who.Id == moment[0].Death.Victim && Math.Abs(a.T - moment[0].Fatal) < 1) is { } alone)
            return $"{alone.Who.Name} took {alone.Attack} alone at {at} to spare the others";
        var names = moment.Select(x => v.Pull.NameOf(x.Death.Victim)).Distinct().ToList();
        return moment.Select(x => x.Attack).Distinct().Count() > 1 || names.Count > 3 ? $"{names.Count} players died at {at}"
            : $"{moment[0].Attack} killed {(names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}")} at {at}";
    }

    // Null when all eight were there at the end.
    private static string? Ending(Pull pull, double before, double t, string attack, string killer)
    {
        var casts = pull.Casts.Where(c => pull.IsEnemy(c.Source) && c.Duration >= LongCast && c.T > before && c.T + c.Duration <= t + 0.5 && c.T + c.Duration > t - CastBefore && !c.Name.StartsWith("unknown_", StringComparison.Ordinal)).ToList();
        // With several enemies at it, the one whose cast ends as somebody dies is the one that matters.
        var cast = casts.LastOrDefault(c => c.SourceName == killer && c.T + c.Duration > t - AsItLands) ?? casts.LastOrDefault();
        if (cast != null && Up(pull, cast.T) is < 8 and var few) return $"{(pull.Casts.Any(c => IsEnrage(c) && Math.Abs(c.T - cast.T) < 0.5) ? $"the enrage ({cast.Name})" : cast.Name)} started with only {Players(few)} at {ReportText.Clock(cast.T)}";
        return Up(pull, t - 0.1) is < 8 and var left ? $"{attack} came with only {Players(left)} up at {ReportText.Clock(t)}" : null;
    }

    private static int Up(Pull pull, double t)
        => pull.Party.Count(m => pull.Deaths.LastOrDefault(d => d.Victim == m.Id && Judge.FatalAt(pull, d) <= t) is not { } death || pull.RaisedAt(death) <= t);

    private static string Players(int count) => count == 1 ? "1 player" : $"{count} players";
}
