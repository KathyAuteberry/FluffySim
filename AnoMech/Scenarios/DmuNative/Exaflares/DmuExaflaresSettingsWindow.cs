using System;
using Dalamud.Bindings.ImGui;

using AnoMech.Scenarios.Umad;
namespace AnoMech.Scenarios.DmuNative.Exaflares;

// Settings panel for the P5 exaflares scenario: pick or randomize each side's column order.
// Mirrors TopP5DeltaSettingsWindow (SettingsGrid two-column layout, "Auto" reset).
public sealed class DmuExaflaresSettingsWindow
{
    public DmuExaflaresStateOverrides Overrides { get; } = new();

    // Index-aligned with the ExaFlareOrder enum (Random = 0, then the six fixed orders).
    private static readonly string[] OrderLabels =
    [
        "Random",
        "1/4 - 2/5 - 3/6",
        "1/4 - 3/6 - 2/5",
        "2/5 - 1/4 - 3/6",
        "2/5 - 3/6 - 1/4",
        "3/6 - 1/4 - 2/5",
        "3/6 - 2/5 - 1/4",
    ];

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
        {
            Overrides.LeftOrder = ExaFlareOrder.Random;
            Overrides.RightOrder = ExaFlareOrder.Random;
        }

        if (SettingsGrid.Begin("##p5exaflares"))
        {
            SettingsGrid.FightOnlyNote();
            DrawOrderRow("Left order:", "##leftorder", Overrides.LeftOrder, v => Overrides.LeftOrder = v);
            DrawOrderRow("Right order:", "##rightorder", Overrides.RightOrder, v => Overrides.RightOrder = v);
            SettingsGrid.End();
        }
    }

    private static void DrawOrderRow(string label, string id, ExaFlareOrder current, Action<ExaFlareOrder> set)
    {
        SettingsGrid.Row(label);
        var idx = (int)current;
        SettingsGrid.ItemWidth(180);
        if (ImGui.Combo(id, ref idx, OrderLabels, OrderLabels.Length))
            set((ExaFlareOrder)idx);
    }
}
