using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.UwuNative.Suppression;

public class UwuSuppressionSettingsWindow
{
    public UwuSuppressionStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##uwusuppression"))
        {
            DrawAssignment();
            SettingsGrid.End();
        }
    }

    private void DrawAssignment()
    {
        var v = Overrides.Assignment;
        SettingsGrid.Row("Assignment (Non-Tank Only):");
        if (ImGui.RadioButton("Auto##assignment", v == UwuSuppressionAssignment.Auto)) Overrides.Assignment = UwuSuppressionAssignment.Auto;
        ImGui.SameLine();
        if (ImGui.RadioButton("Light Pillar##assignment", v == UwuSuppressionAssignment.LightPillar)) Overrides.Assignment = UwuSuppressionAssignment.LightPillar;
        ImGui.SameLine();
        if (ImGui.RadioButton("Mistral Song##assignment", v == UwuSuppressionAssignment.MistralSong)) Overrides.Assignment = UwuSuppressionAssignment.MistralSong;
        ImGui.SameLine();
        if (ImGui.RadioButton("Eruption##assignment", v == UwuSuppressionAssignment.Eruption)) Overrides.Assignment = UwuSuppressionAssignment.Eruption;
        ImGui.SameLine();
        if (ImGui.RadioButton("Gaol##assignment", v == UwuSuppressionAssignment.Gaol)) Overrides.Assignment = UwuSuppressionAssignment.Gaol;
    }

    private void ResetAll()
    {
        Overrides.Assignment = UwuSuppressionAssignment.Auto;
    }
}
