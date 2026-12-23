using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.TopNative.OversampledWaveCannon;

public sealed class TopOversampledWaveCannonSettingsWindow
{
    public TopOversampledWaveCannonStateOverrides Overrides { get; } = new();
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
        {
            Overrides.OmegaCleavesEast = null;
            if (!PerRole.SeatsActive) Overrides.Monitor.Mine = null;
        }
        if (SettingsGrid.Begin("##topoversampled"))
        {
            if (!PerRole.SeatsActive) DrawMonitor();
            TopNativeSettings.BoolRow("Omega's monitors:", "##owcside", Overrides.OmegaCleavesEast, v => Overrides.OmegaCleavesEast = v, "East", "West");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.ResetButton()) Overrides.Monitor.Clear();
        if (SettingsGrid.Begin("##topoversampledplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##topoversampledseat", editingSeat);
            DrawMonitor();
            SettingsGrid.ForcedRecapRow("Monitors set:", Overrides.Monitor);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawMonitor()
        => SettingsGrid.PlayerChoiceRow("monitor:", "##owcmon", Overrides.Monitor, editingSeat, [(true, "Yes"), (false, "No")]);
}
