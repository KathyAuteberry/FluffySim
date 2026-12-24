using System;
using System.Linq;

namespace AnoMech.Scenarios.UcobNative.Exaflares;

public sealed class UcobExaflaresSettingsWindow
{
    public static readonly (int, string)[] Directions = Direction.All.Select(d => (d.Index(), d.Name())).ToArray();

    public static void Row(string label, string id, Direction? current, Action<Direction?> set)
        => SettingsGrid.ChoiceRow(label, id, current?.Index(), v => set(v is { } i ? Direction.All[i] : null), Directions);

    public UcobExaflaresStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobexaflares")) return;
        Row("Rolls toward:", "##ucobexaflaresd", Overrides.Direction, v => Overrides.Direction = v);
        SettingsGrid.End();
    }
}
