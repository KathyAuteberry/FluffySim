using Dalamud.Bindings.ImGui;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.WaveCannon2;

// ImGui panel rendered in the main window's "Scenario config" pane when this
// scenario is active. Owns the StateOverrides instance and writes user choices
// into it.
public sealed class TopWaveCannon2SettingsWindow
{
    public TopWaveCannon2StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.ResetButton()) ResetAll();
        if (SettingsGrid.Begin("##p6wavecannon2"))
        {
            SettingsGrid.FightOnlyNote();
            DrawCosmoArrow();
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.InFirst = null;
    }

    private void DrawCosmoArrow()
    {
        var v = Overrides.InFirst;
        SettingsGrid.Row("Cosmo Arrow:");
        if (ImGui.RadioButton("Auto##cosmo", v == null))  Overrides.InFirst = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("In##cosmo",   v == true))  Overrides.InFirst = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Out##cosmo",  v == false)) Overrides.InFirst = false;
    }
}
