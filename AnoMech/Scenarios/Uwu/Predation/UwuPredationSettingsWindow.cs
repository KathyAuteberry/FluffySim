using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Uwu.Predation;

public class UwuPredationSettingsWindow
{
    public UwuPredationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            ResetAll();
        }

        if (SettingsGrid.Begin("##uwupredation"))
        {
            SettingsGrid.FightOnlyNote();
            SettingsGrid.End();
        }
    }


    private void ResetAll()
    {
        Overrides.CenterDodge = null;
    }
}
