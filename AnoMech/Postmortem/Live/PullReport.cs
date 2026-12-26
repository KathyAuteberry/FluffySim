using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Postmortem.Live;

public sealed record ReportStep(double T, string Text);

public enum Grouping { Mechanic, Phase, Player }

// Everything the chat lines and the window say about one pull. Text only: a session keeps many of
// these, and the pull they came from is large.
public sealed class PullReport
{
    private const int MaxChatLines = 4, MaxDeaths = 8;
    private const string Nobody = "Nobody in particular";
    // A death this soon after its cause needs no line of its own.
    private const double SameMoment = 5;

    public required PlayerNames Names { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required int Number { get; init; }
    public required string Title { get; init; }
    public string Duty { get; init; } = "";
    public DateTimeOffset Entered { get; init; }
    public required string Headline { get; init; }
    public bool Wiped { get; init; }
    public string Mechanic { get; init; } = "";
    // The mechanic alone, for counting; empty when no cause was found.
    public string CauseOf { get; init; } = "";
    public string AtFault { get; init; } = "";
    public IReadOnlyList<string> Culprits { get; init; } = [];
    // Where the pull was lost; empty for duties whose phases aren't known.
    public string Phase { get; init; } = "";
    // What each player killed on the way to the wipe had up, and by how much it wasn't enough.
    public IReadOnlyList<ReportStep> Deaths { get; init; } = [];
    public string Expected { get; init; } = "";
    public string MaybeEarlier { get; init; } = "";
    public IReadOnlyList<ReportStep> Chain { get; init; } = [];
    public IReadOnlyList<ReportStep> Others { get; init; } = [];
    public IReadOnlyList<ReportStep> Evidence { get; init; } = [];
    // What is said right after the wipe, one entry per chat line.
    public IReadOnlyList<string> Chat { get; init; } = [];
    public Stats.PullFacts? Facts { get; internal set; }

    // The headline as one self-contained sentence, for the clipboard and party chat.
    public string Summary => Mechanic == "" ? Headline : $"{Mechanic}: {Headline}";

    public string Instance => $"{Duty} · entered at {Entered.LocalDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    // What ended the pulls so far, the most frequent first. A pull two people lost together counts for both.
    public static IReadOnlyList<(string Name, IReadOnlyList<PullReport> Pulls)> Tally(IEnumerable<PullReport> pulls, Grouping by = Grouping.Mechanic)
    {
        var groups = pulls.Where(p => p.CauseOf != "" || (p.Wiped && by == Grouping.Phase)).SelectMany(p => (by switch
        {
            Grouping.Phase => p.Phase == "" ? [] : [p.Phase],
            Grouping.Player => p.Culprits.Count == 0 ? [Nobody] : p.Culprits,
            _ => (IEnumerable<string>)[p.CauseOf],
        }).Select(name => (Name: name, Pull: p))).GroupBy(x => x.Name).Select(g => (g.Key, (IReadOnlyList<PullReport>)g.Select(x => x.Pull).ToList()));
        return (by == Grouping.Phase ? groups.OrderBy(g => g.Key, StringComparer.Ordinal) : groups.OrderBy(g => g.Key == Nobody).ThenByDescending(g => g.Item2.Count)).ToList();
    }

    public static PullReport From(Verdict v, uint me)
    {
        var pull = v.Pull;
        var names = new PlayerNames(pull.Party, me);
        var others = v.Others.Where(f => f.Impact > Impact.Harmless).Select(f => Step(f, doubt: true)).ToList();
        // The wipe itself kills whoever is left; those deaths explain nothing.
        var first = v.FirstDeath is { } d && !(d.T >= pull.WipeAt && !WasKilled(pull, d)) ? d : null;
        if (pull.Outcome == Outcome.Clear || (pull.WipeAt == null && first == null))
            return new()
            {
                Names = names, Start = pull.Start, Number = pull.Index, Title = TitleOf(pull), Duty = pull.Duty, Entered = pull.Entered, Others = others,
                Headline = pull.Outcome == Outcome.Clear ? "Cleared. Nothing to explain." : "This pull ended without a wipe.",
            };

        var reason = first == null ? null : v.FirstDeathReason ?? DeathCause.First(pull, first, [], null);
        var death = reason == null ? null : new ReportStep(reason.Death.T, Sentence(reason.Text));
        var headline = Headlined(v, pull, reason);
        var ending = new List<ReportStep>();
        if (v.Cause != null && death != null) ending.Add(death);
        if (v.Aftermath != "") ending.Add(new(first!.T, v.Aftermath));
        if (pull.WipeAt is { } wipe) ending.Add(new(wipe, "The party wiped."));
        return new()
        {
            Names = names,
            Start = pull.Start,
            Number = pull.Index, Title = TitleOf(pull), Duty = pull.Duty, Entered = pull.Entered,
            Wiped = true,
            Headline = headline,
            Mechanic = v.Cause is { } c ? $"{c.Mechanic} at {ReportText.Clock(c.T)}" : "",
            CauseOf = v.Cause is { Key: not Judge.ResetKey } counted ? counted.Mechanic : "",
            AtFault = v.Cause is { } f ? string.Join(", ", f.AtFault.Select(m => m.Name).Distinct()) : "",
            Culprits = v.Cause is { Confidence: >= Confidence.Likely } known ? known.AtFault.Select(m => m.Name).Distinct().ToList() : [],
            Phase = Phases.At(pull, v.Cause?.T ?? first?.T ?? pull.WipeAt ?? pull.Length),
            Deaths = first == null ? [] : pull.Deaths.Where(d => d.T >= first.T - 0.05 && pull.Get(d.Victim) != null).Select(d => DeathLine(pull, d)).OfType<ReportStep>().Take(MaxDeaths).ToList(),
            Expected = v.Cause?.Detail ?? "",
            MaybeEarlier = v.Suspect is { } s ? $"{ReportText.Clock(s.T)} {s.Mechanic}: {Sentence(s.Summary)}" : "",
            Chain = v.Chain.Select(x => Step(x, doubt: false)).Concat(ending).OrderBy(x => x.T).ToList(),
            Others = others,
            Evidence = v.Chain.SelectMany(x => x.Evidence).Concat(v.TakenAlone.Select(Alone)).OrderBy(e => e.T).Select(e => new ReportStep(e.T, e.Text)).ToList(),
            Chat = ChatLines(v, headline, death),
        };
    }

    public static PullReport Failed(Pull pull, uint me) => new()
    {
        Names = new(pull.Party, me),
        Start = pull.Start,
        Number = pull.Index, Title = TitleOf(pull), Duty = pull.Duty, Entered = pull.Entered,
        Headline = "This pull could not be analysed. The Dalamud log has the error.",
    };

    private static string Headlined(Verdict v, Pull pull, DeathReason? reason)
    {
        if (v.Cause is { } cause) return $"{(cause.Confidence == Confidence.Certain ? "" : "Most likely: ")}{(cause.FromNorms ? $"{cause.Mechanic} " : "")}{Sentence(cause.Summary)}";
        if (reason == null || LooksLikeReset(pull)) return "Looks like a reset: nobody was killed by a mechanic.";
        return reason.Kind switch
        {
            DeathKind.GaveUp => $"Not sure what caused this. The party dropped off the arena from {ReportText.Clock(reason.Death.T)} on, before any attack had killed someone.",
            DeathKind.Enrage => Sentence(reason.Text),
            _ => $"Not sure what caused this. First death: {Sentence(reason.Text)}",
        };
    }

    // The cause, then only what adds to it: how it grew into the wipe, and any other mistake that
    // would have ended the pull by itself.
    private static List<string> ChatLines(Verdict v, string headline, ReportStep? death)
    {
        if (v.Cause is not { } cause) return [headline];
        var lines = new List<string> { $"{ReportText.Clock(cause.T)} {(cause.FromNorms ? "" : $"{cause.Mechanic}: ")}{headline}{(cause.Detail == "" ? "" : $" {Sentence(cause.Detail)}")}" };
        // Chat has no line of its own for who is blamed.
        if (cause.Confidence >= Confidence.Likely && cause.AtFault.Select(m => m.Name).Distinct().Where(n => !lines[0].Contains(n, StringComparison.Ordinal)).ToList() is { Count: > 0 } unnamed)
            lines[0] += $" Blamed on: {string.Join(", ", unnamed)}.";
        var more = v.Chain.Skip(1).Where(f => f.Key != Judge.ResetKey).Select(f => (f.T, Text: $"This led to {f.Mechanic} at {ReportText.Clock(f.T)}: {Sentence(f.Summary)}"))
            .Concat(v.AlsoDecisive.Where(f => f.Summary != cause.Summary)
                .Select(f => (f.T, Text: $"Would also have wiped you, {ReportText.Clock(f.T)} {f.Mechanic}{(f.FromNorms ? "" : ":")} {Sentence(f.Summary)}{Doubt(f)}"))).ToList();
        if (death != null && WasKilled(v.Pull, v.FirstDeath!) && death.T > cause.T + SameMoment && !v.Chain.Skip(1).Any(f => Math.Abs(f.T - death.T) <= SameMoment))
            more.Add((death.T, $"First death: {death.Text}"));
        if (v.Aftermath != "") more.Add((cause.T, v.Aftermath));
        lines.AddRange(more.OrderBy(x => x.T).Select(x => x.Text).Distinct().Take(MaxChatLines - 1));
        return lines;
    }

    private static Evidence Alone(TakenAlone a)
        => new(a.T, $"{a.Who.Name} took {a.Attack} alone and well away from everyone. Their group was short after an earlier death, so this spared {string.Join(" and ", a.Spared.Select(m => m.Name))} the damage penalty of a stack that is too small.");

    private static ReportStep? DeathLine(Pull pull, Death death)
    {
        if (DeathCause.Fatal(pull, death).Hit is not { } hit || !pull.IsEnemy(hit.Source)) return null;
        var over = hit.Damage - hit.HpBefore;
        return new(hit.T, $"{pull.NameOf(death.Victim)} died to {DeathCause.Attack(pull, hit)}: {ReportText.Number(hit.Damage)} damage on {ReportText.Number(hit.HpBefore)} of {ReportText.Number(hit.MaxHp)} HP{(over > 0 ? $", {ReportText.Number(over)} too much" : ", together with other damage")}. {Mitigation.Describe(pull, hit)}");
    }

    // Everybody down without a single hit to show for it: they jumped, or left the arena together.
    private static bool LooksLikeReset(Pull pull) => pull.Deaths.Where(d => Pull.IsPlayer(d.Victim)).All(d => !WasKilled(pull, d));

    private static string TitleOf(Pull pull)
        => $"Pull {pull.Index} · {pull.Start.LocalDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)} · {ReportText.Clock(pull.WipeAt ?? pull.Length)} · {pull.Outcome switch { Outcome.Wipe => "wipe", Outcome.Clear => "clear", _ => "left" }}";

    private static bool WasKilled(Pull pull, Death death) => death.KillerName != "" || DeathCause.Fatal(pull, death) is not (null, null);

    private static ReportStep Step(Finding f, bool doubt) => new(f.T, $"{f.Mechanic}{(f.FromNorms ? "" : ":")} {Sentence(f.Summary)}{(doubt ? Doubt(f) : "")}");

    private static string Sentence(string text) => text.Length == 0 || text[^1] is '.' or '!' or '?' ? text : text + ".";

    private static string Doubt(Finding f) => f.Confidence switch { Confidence.Certain => "", Confidence.Likely => " (likely)", _ => " (not certain)" };
}
