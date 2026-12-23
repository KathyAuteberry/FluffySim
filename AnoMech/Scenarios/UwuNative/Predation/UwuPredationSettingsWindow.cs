using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.UwuNative.Predation;

public class UwuPredationSettingsWindow
{
    public UwuPredationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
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
