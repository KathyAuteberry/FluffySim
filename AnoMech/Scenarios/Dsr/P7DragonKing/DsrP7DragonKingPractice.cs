namespace AnoMech.Scenarios.Dsr.P7DragonKing;

public enum DsrP7Practice
{
    WholePhase,
    ExaflaresEdge,
    AkhMornsEdge,
    GigaflaresEdge,
    MornAfahsEdge,
}

public sealed record DsrP7PracticeEntry(DsrP7Practice Practice, string Label, float Start, float End);

// Each Edge is practised as its first occurrence, with the Ascalon and the pair of Trinities that
// follow it; the run picks up with the Dragon-king and the party where the phase would have them.
public static class DsrP7DragonKingPractice
{
    public static readonly DsrP7PracticeEntry[] All =
    [
        new(DsrP7Practice.WholePhase, "Dragon-king Thordan", 0f, DsrP7DragonKingScenario.End),
        new(DsrP7Practice.ExaflaresEdge, "Exaflare's Edge", 13.2f, 36.9f),
        new(DsrP7Practice.AkhMornsEdge, "Akh Morn's Edge", 36.9f, 61.3f),
        new(DsrP7Practice.GigaflaresEdge, "Gigaflare's Edge", 61.3f, 93.4f),
        new(DsrP7Practice.MornAfahsEdge, "Morn Afah's Edge", 221.2f, DsrP7DragonKingScenario.End),
    ];

    public static DsrP7PracticeEntry Of(DsrP7Practice practice) => All[(int)practice];
}
