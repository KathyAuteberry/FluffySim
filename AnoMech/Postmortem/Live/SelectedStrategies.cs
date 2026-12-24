using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Scenarios;

namespace AnoMech.Postmortem.Live;

public static class SelectedStrategies
{
    // How the configuration names a strategy.
    public static string Key(IScenarioAi ai) => $"{ai.Group}\n{ai.Name}";

    // The strategy group last picked for a duty. The scenario selected last decides; otherwise the
    // duty's scenarios have to agree, since nothing says which of them was picked most recently.
    public static string? Group(IEnumerable<IScenario> scenarios, IReadOnlyDictionary<string, string> saved, string lastSelected, uint territory)
    {
        var picked = scenarios.Where(s => s.Phase.Zone.TerritoryId == territory)
            .Select(s => (Name: s.FullName(), Group: saved.TryGetValue(s.FullName(), out var key) ? s.AiStrats.FirstOrDefault(ai => Key(ai) == key)?.Group : null))
            .Where(p => ReviewDuties.Strategy(territory, p.Group) != null).ToList();
        if (picked.FirstOrDefault(p => p.Name == lastSelected).Group is { } last) return last;
        return picked.Select(p => p.Group).Distinct().Count() == 1 ? picked[0].Group : null;
    }
}
