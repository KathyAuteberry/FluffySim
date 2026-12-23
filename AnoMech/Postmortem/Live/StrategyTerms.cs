using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AnoMech.Postmortem.Live;

public sealed record StrategyTerm(uint Territory, string Group, string Text);

// What a description says for certain; null where it says nothing. Unclear when it names a strategy but
// contradicts itself or rules it out.
public readonly record struct Described(string? Group, TrineVersion? Trine, bool Unclear = false);

// What Party Finder descriptions call each strategy. Add a term here only when it is known to be used.
public static class StrategyTerms
{
    private static readonly StrategyTerm[] All =
    [
        new(ReviewDuties.DancingMad, "Mana", "ヤーン"),
        new(ReviewDuties.DancingMad, "Mana", "Yan"),
        new(ReviewDuties.DancingMad, "Elemental", "Megabin"),
        new(ReviewDuties.FuturesRewritten, "Mana", "リリド"),
        // "The usual".
        new(ReviewDuties.FuturesRewritten, "Mana", "いつもの"),
        new(ReviewDuties.FuturesRewritten, "Elemental", "Kanabin"),
    ];

    // Short for 旧トライン, the old Trine; in Dancing Mad nothing else is called that.
    private const string Old = "旧";

    // Right after a term these say that it is not the one being played.
    private static readonly string[] Denials = ["以外", "不可", "NG", "禁止", "デハナ", "ジャナ", "×"];

    private static readonly Described Contradiction = new(null, null, true);

    // Nothing is taken from a description that contradicts itself.
    public static Described Read(uint territory, string description)
    {
        var text = Plain(description);
        var groups = new HashSet<string>();
        foreach (var term in All.Where(t => t.Territory == territory))
        foreach (var end in Ends(text, Plain(term.Text)))
        {
            if (Denied(text[end..])) return Contradiction;
            groups.Add(term.Group);
        }
        if (groups.Count > 1) return Contradiction;
        var group = groups.FirstOrDefault();
        TrineVersion? trine = null;
        if (territory == ReviewDuties.DancingMad)
            foreach (var end in Ends(text, Old))
            {
                var rest = text[end..];
                if (rest.StartsWith("トライン", StringComparison.Ordinal)) rest = rest["トライン".Length..];
                var both = end > Old.Length && text[end - Old.Length - 1] == '新' || rest.TrimStart(' ', '/', '・', 'カ').StartsWith('新');
                if (group == "Elemental" || both || Denied(rest)) return Contradiction;
                trine = TrineVersion.Old;
            }
        return new(group, trine);
    }

    // Full-width letters, half-width katakana and hiragana become one form, and case no longer matters.
    public static string Plain(string text)
        => string.Concat(text.Normalize(NormalizationForm.FormKC).ToUpperInvariant().Select(c => c is >= 'ぁ' and <= 'ゖ' ? (char)(c + 0x60) : c));

    private static bool Denied(string rest) => Denials.Any(d => rest.TrimStart().StartsWith(d, StringComparison.Ordinal));

    // Where each appearance of the word ends. Latin letters around it make it part of another word;
    // Japanese descriptions run words together, so kana around it mean nothing.
    private static IEnumerable<int> Ends(string text, string word)
    {
        for (var at = text.IndexOf(word, StringComparison.Ordinal); at >= 0; at = text.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            var end = at + word.Length;
            if ((at == 0 || !Joined(text[at - 1], word[0])) && (end == text.Length || !Joined(word[^1], text[end]))) yield return end;
        }
    }

    private static bool Joined(char a, char b) => char.IsAsciiLetter(a) && char.IsAsciiLetter(b);
}
