using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu;

public static class UwuSettings
{
    // One row of radio buttons: Auto (null) followed by the named choices.
    public static void ChoiceRow<T>(string label, string id, T? current, Action<T?> set, IReadOnlyList<(T Value, string Name)> choices)
        where T : struct
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) set(null);
        foreach (var (value, name) in choices)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{name}{id}{value}", current is { } c && EqualityComparer<T>.Default.Equals(c, value))) set(value);
        }
    }
}
