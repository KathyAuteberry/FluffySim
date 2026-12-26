using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Live;

namespace AnoMech.Postmortem.Stats;

public enum PullEnd { Wipe, Clear }

public sealed record Seat(uint EntityId, string Name, string World, uint Job = 0);

// What the record keeps of one analysed pull. Counts is false for a restart nobody is to blame for
// and for a pull that just stopped.
public sealed record PullFacts(DateTimeOffset Start, uint Territory, double Length, PullEnd End, bool Counts,
    string Mechanic, bool Certain, IReadOnlyList<Seat> Party, IReadOnlyList<uint> AtFault, uint Recorder)
{
    public PullDetail? Detail { get; init; }
    public bool First { get; init; }
    public PartySetup? Setup { get; init; }

    public static PullFacts? Of(PullReport report) => report.Facts is { } facts ? facts with { Detail = PullDetail.Of(report) } : null;

    public static PullFacts Of(Verdict v, uint recorder)
    {
        var pull = v.Pull;
        var clear = pull.Outcome == Outcome.Clear;
        var cause = !clear && v.Cause is { Confidence: >= Confidence.Likely, Key: not Judge.ResetKey } found ? found : null;
        return new(pull.Start, pull.Territory, pull.WipeAt ?? pull.Length, clear ? PullEnd.Clear : PullEnd.Wipe, clear || cause != null || IsWipe(v),
            cause?.Mechanic ?? "", cause?.Confidence == Confidence.Certain,
            pull.Party.Select(m => new Seat(m.Id, m.Name, m.World, m.Job)).ToList(),
            cause?.AtFault.Select(m => m.Id).Distinct().ToList() ?? [], recorder) { First = pull.First };
    }

    // Everybody down without a hit to show for it is a restart, whether or not a check said so.
    private static bool IsWipe(Verdict v)
        => v.Cause?.Key != Judge.ResetKey && v.FirstDeath != null && v.FirstDeathReason?.Kind != DeathKind.GaveUp
           && v.Pull.Deaths.Any(d => Pull.IsPlayer(d.Victim) && (d.KillerName != "" || DeathCause.Fatal(v.Pull, d) is not (null, null)));
}
