using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Postmortem.Live;

public sealed record ReportStep(double T, string Text);

// Everything the chat lines and the window say about one pull. Text only: a session keeps many of
// these, and the pull they came from is large.
public sealed class PullReport
{
    private const int MaxChatLines = 4;
    // A death this soon after its cause needs no line of its own.
    private const double SameMoment = 5;
    private const float ArenaEdge = 25;

    public required PlayerNames Names { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required int Number { get; init; }
    public required string Title { get; init; }
    public required string Headline { get; init; }
    public bool Wiped { get; init; }
    public string Mechanic { get; init; } = "";
    // The mechanic alone, for counting; empty when no cause was found.
    public string CauseOf { get; init; } = "";
    public string AtFault { get; init; } = "";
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

    // What ended the pulls so far, the most frequent first.
    public static IReadOnlyList<(string Mechanic, IReadOnlyList<PullReport> Pulls)> Tally(IEnumerable<PullReport> pulls)
        => pulls.Where(p => p.CauseOf != "").GroupBy(p => p.CauseOf).Select(g => (g.Key, (IReadOnlyList<PullReport>)g.ToList()))
            .OrderByDescending(g => g.Item2.Count).ToList();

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
                Names = names, Start = pull.Start, Number = pull.Index, Title = TitleOf(pull), Others = others,
                Headline = pull.Outcome == Outcome.Clear ? "Cleared. Nothing to explain." : "This pull ended without a wipe.",
            };

        var death = first == null ? null : new ReportStep(first.T, $"{pull.NameOf(first.Victim)} died{Reason(pull, first)}.");
        var headline = Headlined(v, pull, first, death);
        var ending = new List<ReportStep>();
        if (v.Cause != null && death != null) ending.Add(death);
        if (pull.WipeAt is { } wipe) ending.Add(new(wipe, "The party wiped."));
        return new()
        {
            Names = names,
            Start = pull.Start,
            Number = pull.Index, Title = TitleOf(pull),
            Wiped = true,
            Headline = headline,
            Mechanic = v.Cause is { } c ? $"{c.Mechanic} at {ReportText.Clock(c.T)}" : "",
            CauseOf = v.Cause is { Key: not Judge.ResetKey } counted ? counted.Mechanic : "",
            AtFault = v.Cause is { } f ? string.Join(", ", f.AtFault.Select(m => m.Name).Distinct()) : "",
            Expected = v.Cause?.Detail ?? "",
            MaybeEarlier = v.Suspect is { } s ? $"{ReportText.Clock(s.T)} {s.Mechanic}: {Sentence(s.Summary)}" : "",
            Chain = v.Chain.Select(x => Step(x, doubt: false)).Concat(ending).OrderBy(x => x.T).ToList(),
            Others = others,
            Evidence = v.Chain.SelectMany(x => x.Evidence).OrderBy(e => e.T).Select(e => new ReportStep(e.T, e.Text)).ToList(),
            Chat = ChatLines(v, headline, death),
        };
    }

    public static PullReport Failed(Pull pull, uint me) => new()
    {
        Names = new(pull.Party, me),
        Start = pull.Start,
        Number = pull.Index, Title = TitleOf(pull),
        Headline = "This pull could not be analysed. The Dalamud log has the error.",
    };

    private static string Headlined(Verdict v, Pull pull, Death? first, ReportStep? death)
    {
        if (v.Cause is { } cause) return $"{(cause.Confidence == Confidence.Certain ? "" : "Most likely: ")}{Sentence(cause.Summary)}";
        if (death == null || LooksLikeReset(pull)) return "Looks like a reset: nobody was killed by a mechanic.";
        return $"Not sure what caused this. First death at {ReportText.Clock(first!.T)}: {death.Text}";
    }

    // The cause, then only what adds to it: how it grew into the wipe, and any other mistake that
    // would have ended the pull by itself.
    private static List<string> ChatLines(Verdict v, string headline, ReportStep? death)
    {
        if (v.Cause is not { } cause) return [headline];
        var lines = new List<string> { $"{ReportText.Clock(cause.T)} {cause.Mechanic}: {headline}{(cause.Detail == "" ? "" : $" {Sentence(cause.Detail)}")}" };
        var more = v.Chain.Skip(1).Select(f => (f.T, Text: $"This led to {f.Mechanic} at {ReportText.Clock(f.T)}: {Sentence(f.Summary)}"))
            .Concat(v.AlsoDecisive.Where(f => f.Summary != cause.Summary)
                .Select(f => (f.T, Text: $"Would also have wiped you, {ReportText.Clock(f.T)} {f.Mechanic}: {Sentence(f.Summary)}{Doubt(f)}"))).ToList();
        if (death != null && WasKilled(v.Pull, v.FirstDeath!) && death.T > cause.T + SameMoment && !v.Chain.Skip(1).Any(f => Math.Abs(f.T - death.T) <= SameMoment))
            more.Add((death.T, $"First death at {ReportText.Clock(death.T)}: {death.Text}"));
        lines.AddRange(more.OrderBy(x => x.T).Select(x => x.Text).Distinct().Take(MaxChatLines - 1));
        return lines;
    }

    // Everybody down without a single hit to show for it: they jumped, or left the arena together.
    private static bool LooksLikeReset(Pull pull) => pull.Deaths.Where(d => Pull.IsPlayer(d.Victim)).All(d => !WasKilled(pull, d));

    private static string TitleOf(Pull pull)
        => $"Pull {pull.Index} · {pull.Start.LocalDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)} · {ReportText.Clock(pull.WipeAt ?? pull.Length)} · {pull.Outcome switch { Outcome.Wipe => "wipe", Outcome.Clear => "clear", _ => "left" }}";

    private static bool WasKilled(Pull pull, Death death) => death.KillerName != "" || LastHit(pull, death) is { } hit && Lethal(hit);

    private static bool Lethal(Hit hit) => hit.Damage >= hit.HpBefore;

    // The hit is logged before its damage lands, which is what kills. Of several, the one that was
    // enough by itself.
    private static Hit? LastHit(Pull pull, Death death)
        => pull.Hits.Where(h => h.Target == death.Victim && h.Damage > 0 && (h.Kind is HitKind.Damage or HitKind.Blocked or HitKind.Parried) && h.T <= death.T && h.T > death.T - 4)
            .OrderBy(Lethal).ThenBy(h => h.T).LastOrDefault();

    private static string Reason(Pull pull, Death death)
    {
        if (LastHit(pull, death) is { } hit && (Lethal(hit) || death.KillerName != ""))
        {
            var numbers = string.Create(CultureInfo.InvariantCulture, $"{hit.Damage:N0} damage with {hit.HpBefore:N0} HP left");
            return $"{(Lethal(hit) ? " to" : ", last hit by")} {AttackName(pull, hit)} ({numbers})";
        }
        if (death.KillerName != "") return $" to {death.KillerName}";
        return pull.At(death.Victim, death.T) is { Age: < 1 } at && at.At.Length() > ArenaEdge
            ? " at the edge of the arena, without being hit" : ", and the log shows no hit that explains it";
    }

    private static string AttackName(Pull pull, Hit hit)
    {
        // Players only hurt each other while confused.
        if (Pull.IsPlayer(hit.Source)) return $"an attack by {hit.SourceName}{(pull.Statuses.Any(s => s.Target == hit.Source && s.Name == "Confused" && s.ActiveAt(hit.T)) ? ", who was confused" : "")}";
        return hit.Name.StartsWith("unknown_", StringComparison.Ordinal) ? $"an attack by {hit.SourceName}" : hit.Name;
    }

    private static ReportStep Step(Finding f, bool doubt) => new(f.T, $"{f.Mechanic}: {Sentence(f.Summary)}{(doubt ? Doubt(f) : "")}");

    private static string Sentence(string text) => text.Length == 0 || text[^1] is '.' or '!' or '?' ? text : text + ".";

    private static string Doubt(Finding f) => f.Confidence switch { Confidence.Certain => "", Confidence.Likely => " (likely)", _ => " (not certain)" };
}
