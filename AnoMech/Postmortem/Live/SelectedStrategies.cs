using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Scenarios;

namespace AnoMech.Postmortem.Live;

public static class SelectedStrategies
{
    // How the configuration names a strategy.
    public static string Key(IScenarioAi ai) => $"{ai.Group}\n{ai.Name}";

    // The strategy last picked for each scenario; one never picked, or since removed, is left out.
    public static IReadOnlyDictionary<Type, string> Of(IEnumerable<IScenario> scenarios, IReadOnlyDictionary<string, string> saved)
    {
        var picked = scenarios.Select(s => (Type: s.GetType(), Name: saved.TryGetValue(s.FullName(), out var key) ? s.AiStrats.FirstOrDefault(ai => Key(ai) == key)?.Name : null));
        // Some types are listed more than once, as variants. Different picks leave the question open.
        return picked.Where(p => p.Name != null).GroupBy(p => p.Type, p => p.Name!).Where(g => g.Distinct().Count() == 1).ToDictionary(g => g.Key, g => g.First());
    }
}
