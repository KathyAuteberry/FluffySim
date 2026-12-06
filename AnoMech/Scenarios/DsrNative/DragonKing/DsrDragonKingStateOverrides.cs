using System.Collections.Generic;

namespace AnoMech.Scenarios.DsrNative.DragonKing;

public sealed class DsrDragonKingStateOverrides
{
    public IReadOnlyList<IReadOnlyList<int>>? ExaflareHeadings { get; set; }
    public AscalonElement? ForcedElement { get; set; }
    public IReadOnlyList<AscalonElement>? Elements { get; set; }
    public IReadOnlyList<IReadOnlyList<int>>? GigaflareOrder { get; set; }
    public DsrP7Practice Practice { get; set; }
}
