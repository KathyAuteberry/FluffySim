using System.Collections.Generic;

namespace AnoMech.Postmortem;

// Certain: the log shows the mistake itself. Likely: the log shows its result, and one explanation fits.
// Possible: worth a mention, never enough to name someone as the cause.
public enum Confidence { Possible, Likely, Certain }

// What the mistake costs if nobody saves it.
public enum Impact { Harmless, Hurts, Kills, Wipes }

public sealed record Evidence(double T, string Text);

// One thing that went wrong. AtFault is who did it, never merely who suffered: a player killed by
// someone else's mistake belongs in Victims. Leave AtFault empty when the log can't tell.
public sealed record Finding(double T, string Mechanic, string Summary)
{
    // What should have happened, and how that differs from what did.
    public string Detail { get; init; } = "";
    public IReadOnlyList<Member> AtFault { get; init; } = [];
    public IReadOnlyList<uint> Victims { get; init; } = [];
    public Confidence Confidence { get; init; } = Confidence.Likely;
    public Impact Impact { get; init; } = Impact.Kills;
    // The log shows the mechanic itself failing because of this, even if nobody died of it.
    public bool MechanicFailed { get; init; }
    // The latest time a death can still be this mistake's doing.
    public double Until { get; init; } = T + 10;
    // Learned from other pulls instead of written for the mechanic; gives way to any check that knows it.
    public bool FromNorms { get; init; }
    public IReadOnlyList<Evidence> Evidence { get; init; } = [];
    // Names this finding so an earlier one can claim it as its consequence.
    public string Key { get; init; } = "";
    public IReadOnlyList<string> LeadsTo { get; init; } = [];
}
