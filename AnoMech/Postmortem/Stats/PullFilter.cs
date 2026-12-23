using System.Linq;

namespace AnoMech.Postmortem.Stats;

public enum PullKind { All, Blamed, Wipes, Clears, Corrected }

// Person narrows the pulls to theirs, and is who "blamed" is about; without one it is anybody.
public sealed record PullFilter(int? Person = null, uint? Duty = null, PullKind Kind = PullKind.All, string? Mechanic = null)
{
    public bool Matches(SavedPull pull)
        => (Person is not { } who || pull.Party.Contains(who))
           && (Duty is not { } duty || pull.Territory == duty)
           && (Mechanic == null || (pull.End == PullEnd.Wipe && pull.Mechanic == Mechanic))
           && Kind switch
           {
               PullKind.Blamed => pull.End == PullEnd.Wipe && (Person is { } p ? pull.Fault.People.Contains(p) : pull.Fault.Sharers > 0),
               PullKind.Wipes => pull.End == PullEnd.Wipe,
               PullKind.Clears => pull.End == PullEnd.Clear,
               PullKind.Corrected => pull.Correction != null,
               _ => true,
           };
}
