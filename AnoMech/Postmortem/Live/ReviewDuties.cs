using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Live;

// Group is the IScenarioAi.Group the strategy's scenarios carry; Label is what a player calls it.
public sealed record ReviewStrategy(string Group, string Label);

public sealed record ReviewDuty(uint Territory, string Name, IReadOnlyList<ReviewStrategy> Strategies);

public static class ReviewDuties
{
    public const uint FuturesRewritten = 1238, DancingMad = 1363;

    public static readonly IReadOnlyList<ReviewDuty> All =
    [
        new(FuturesRewritten, "Futures Rewritten (Ultimate)", [new("Mana", "Mana"), new("Elemental", "Kanabin (Elemental)")]),
        new(DancingMad, "Dancing Mad (Ultimate)", [new("Mana", "Yan (Mana)"), new("Elemental", "Megabin (Elemental)")]),
    ];

    public static ReviewDuty? Of(uint territory) => All.FirstOrDefault(d => d.Territory == territory);

    public static ReviewStrategy? Strategy(uint territory, string? group) => Of(territory)?.Strategies.FirstOrDefault(s => s.Group == group);
}
