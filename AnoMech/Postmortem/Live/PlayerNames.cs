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

    private readonly Dictionary<string, (string Label, bool You)> players;
    private readonly Regex? pattern;

    public PlayerNames(IReadOnlyList<Member> party, uint me)
    {
        var labels = Labels(party);
        // Two players of the same name can't be told apart in a sentence, so neither is singled out.
        players = party.Where(m => m.Name.Length > 0).GroupBy(m => m.Name)
            .ToDictionary(g => g.Key, g => (string.Join("/", g.Select(m => labels[m.Id])), g.Count() == 1 && g.First().Id == me));
        if (players.Count > 0)
            pattern = new($@"(?<!\w)(?:{string.Join('|', players.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape))})(?!\w)", RegexOptions.CultureInvariant);
    }

    public IReadOnlyList<TextPart> Split(string text, bool hideOthers)
    {
        var parts = new List<TextPart>();
        var at = 0;
        foreach (Match match in pattern?.Matches(text) ?? Enumerable.Empty<Match>())
        {
            if (match.Index > at) parts.Add(new(text[at..match.Index]));
            var (label, you) = players[match.Value];
            var shown = hideOthers ? label : match.Value;
            // "You" alone would break the grammar of sentences written about someone.
            parts.Add(new(you ? $"{shown} (you)" : shown, true, you));
            at = match.Index + match.Length;
        }
        if (at < text.Length) parts.Add(new(text[at..]));
        return parts;
    }

    public string Plain(string text, bool hideOthers) => string.Concat(Split(text, hideOthers).Select(p => p.Text));

    // For other people's eyes: nobody is "you" there.
    public string Shared(string text, bool hideOthers)
        => hideOthers ? pattern?.Replace(text, m => players[m.Value].Label) ?? text : text;

    private static Dictionary<uint, string> Labels(IReadOnlyList<Member> party)
    {
        var labels = party.ToDictionary(m => m.Id, m => m.Role is { } role ? Seats[(int)role] : JobName(m.Job));
        foreach (var same in party.GroupBy(m => labels[m.Id]).Where(g => g.Count() > 1).ToList())
            foreach (var (member, i) in same.Select((m, i) => (m, i))) labels[member.Id] += $" {i + 1}";
        return labels;
    }

    private static string JobName(uint job) => job switch
    {
        1 or 19 => "PLD", 2 or 20 => "MNK", 3 or 21 => "WAR", 4 or 22 => "DRG", 5 or 23 => "BRD", 6 or 24 => "WHM", 7 or 25 => "BLM",
        26 or 27 => "SMN", 28 => "SCH", 29 or 30 => "NIN", 31 => "MCH", 32 => "DRK", 33 => "AST", 34 => "SAM", 35 => "RDM", 36 => "BLU",
        37 => "GNB", 38 => "DNC", 39 => "RPR", 40 => "SGE", 41 => "VPR", 42 => "PCT",
        _ => "Player",
    };
}
