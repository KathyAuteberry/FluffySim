using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AnoMech.Postmortem.Live;

public readonly record struct TextPart(string Text, bool IsPlayer = false, bool IsYou = false);

// Finds the party's names in finished sentences, so hiding them can be switched at any time and
// covers whatever a check wrote.
public sealed class PlayerNames
{
    private static readonly string[] Seats = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    private const string Unknown = "Player";

    private readonly Dictionary<string, (string Label, bool You, string Job)> players;
    private readonly Regex? pattern;

    public PlayerNames(IReadOnlyList<Member> party, uint me)
    {
        var labels = Labels(party);
        // Two players of the same name can't be told apart in a sentence, so neither is singled out.
        players = party.Where(m => m.Name.Length > 0).GroupBy(m => m.Name)
            .ToDictionary(g => g.Key, g => (string.Join("/", g.Select(m => labels[m.Id])), g.Count() == 1 && g.First().Id == me, g.Count() == 1 ? JobIfKnown(g.First().Job) : ""));
        if (players.Count > 0)
            pattern = new($@"(?<!\w)(?:{string.Join('|', players.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape))})(?!\w)", RegexOptions.CultureInvariant);
    }

    public IReadOnlyList<TextPart> Split(string text, bool hideOthers)
    {
        var parts = new List<TextPart>();
        var at = 0;
        var mentions = Mentions(text);
        var first = Introductions(text, mentions);
        foreach (var match in mentions)
        {
            if (match.Index > at) parts.Add(new(text[at..match.Index]));
            var (label, you, _) = players[match.Value];
            var shown = hideOthers ? label : match.Value;
            var job = hideOthers || !first.Contains(match.Index) ? "" : JobOf(match.Value);
            // "You" alone would break the grammar of sentences written about someone.
            parts.Add(new(you ? $"{shown} (you)" : shown + job, true, you));
            at = match.Index + match.Length;
        }
        if (at < text.Length) parts.Add(new(text[at..]));
        return parts;
    }

    public string Plain(string text, bool hideOthers) => string.Concat(Split(text, hideOthers).Select(p => p.Text));

    // For other people's eyes: nobody is "you" there.
    public string Shared(string text, bool hideOthers)
    {
        var first = Introductions(text, Mentions(text));
        return pattern?.Replace(text, m => hideOthers ? players[m.Value].Label
            : players[m.Value].You || !first.Contains(m.Index) ? m.Value : m.Value + JobOf(m.Value)) ?? text;
    }

    private IReadOnlyList<Match> Mentions(string text) => pattern?.Matches(text).ToList() ?? [];

    // Where a text says who somebody is: once each, and in front of "'s" only when there is no better place.
    internal static HashSet<int> Introductions(string text, IEnumerable<Match> mentions)
        => mentions.GroupBy(m => m.Value).Select(g => (g.FirstOrDefault(m => !text.AsSpan(m.Index + m.Length).StartsWith("'s")) ?? g.First()).Index).ToHashSet();

    private string JobOf(string name) => players[name].Job is { Length: > 0 } job ? $" ({job})" : "";

    private static Dictionary<uint, string> Labels(IReadOnlyList<Member> party)
    {
        var labels = party.ToDictionary(m => m.Id, m => m.Role is { } role ? Seats[(int)role] : JobName(m.Job));
        foreach (var same in party.GroupBy(m => labels[m.Id]).Where(g => g.Count() > 1).ToList())
            foreach (var (member, i) in same.Select((m, i) => (m, i))) labels[member.Id] += $" {i + 1}";
        return labels;
    }

    // Empty when the log never said.
    public static string JobIfKnown(uint job) => JobName(job) is var name and not Unknown ? name : "";

    private static string JobName(uint job) => job switch
    {
        1 or 19 => "PLD", 2 or 20 => "MNK", 3 or 21 => "WAR", 4 or 22 => "DRG", 5 or 23 => "BRD", 6 or 24 => "WHM", 7 or 25 => "BLM",
        26 or 27 => "SMN", 28 => "SCH", 29 or 30 => "NIN", 31 => "MCH", 32 => "DRK", 33 => "AST", 34 => "SAM", 35 => "RDM", 36 => "BLU",
        37 => "GNB", 38 => "DNC", 39 => "RPR", 40 => "SGE", 41 => "VPR", 42 => "PCT",
        _ => Unknown,
    };
}
