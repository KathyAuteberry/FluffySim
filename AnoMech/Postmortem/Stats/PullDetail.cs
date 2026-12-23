using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AnoMech.Postmortem.Live;

namespace AnoMech.Postmortem.Stats;

// The review of one pull as it was told. On record it names people as {id}, so that somebody
// renamed or forgotten is so in every old review too.
public sealed record PullDetail(string Headline, string When, string Phase, string Expected, string Earlier,
    IReadOnlyList<ReportStep> Chain, IReadOnlyList<ReportStep> Deaths, IReadOnlyList<ReportStep> Others, IReadOnlyList<ReportStep> Evidence)
{
    private static readonly Regex Token = new(@"\{(\d+)\}", RegexOptions.CultureInvariant);

    public static PullDetail Of(PullReport r) => new(r.Headline, r.Mechanic, r.Phase, r.Expected, r.MaybeEarlier, r.Chain, r.Deaths, r.Others, r.Evidence);

    // Anyone `person` can't place becomes {0}, which stands for nobody on record.
    public PullDetail WithoutNames(IReadOnlyList<Seat> party, Func<Seat, int> person)
    {
        var ids = party.Where(s => s.Name != "").GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count() == 1 ? person(g.First()) : 0);
        if (ids.Count == 0) return this;
        var names = new Regex($@"(?<!\w)(?:{string.Join('|', ids.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape))})(?!\w)", RegexOptions.CultureInvariant);
        return Rewrite(text => names.Replace(text, m => $"{{{ids[m.Value]}}}"));
    }

    // `tag` says who somebody is, such as their job, and is added once in each text.
    public PullDetail WithNames(Func<int, string> name, Func<int, string>? tag = null) => Rewrite(text =>
    {
        var first = PlayerNames.Introductions(text, Token.Matches(text));
        return Token.Replace(text, m => int.Parse(m.Groups[1].Value) is var id && tag != null && first.Contains(m.Index) ? name(id) + tag(id) : name(id));
    });

    public PullDetail Merged(int from, int into) => Rewrite(text => text.Replace($"{{{from}}}", $"{{{into}}}", StringComparison.Ordinal));

    private PullDetail Rewrite(Func<string, string> f)
    {
        IReadOnlyList<ReportStep> Steps(IReadOnlyList<ReportStep> steps) => steps.Select(s => s with { Text = f(s.Text) }).ToList();
        return new(f(Headline), When, Phase, f(Expected), f(Earlier), Steps(Chain), Steps(Deaths), Steps(Others), Steps(Evidence));
    }
}
