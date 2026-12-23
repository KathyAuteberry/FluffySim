using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.UwuNative.WakingTitan;

public sealed class UwuWakingTitanSettingsWindow
{
    public UwuWakingTitanStateOverrides Overrides { get; } = new();

    // Which seat the per-player row is showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.OffTank;

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuwakingtitan")) return;
        if (!PerRole.SeatsActive) DrawGaol();
        SettingsGrid.ChoiceRow("Titan jumps:", "##uwuwtland", Overrides.Landing, v => Overrides.Landing = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        SettingsGrid.ChoiceRow("Hole:", "##uwuwthole", Overrides.HoleSide, v => Overrides.HoleSide = v,
            [(1, "Titan's left"), (-1, "Titan's right")]);
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Reset to defaults")) Overrides.Gaol.Clear();
        if (SettingsGrid.Begin("##uwuwakingtitanplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##uwuwtseat", editingSeat);
            DrawGaol();
            SettingsGrid.ForcedRecapRow("Gaols set:", Overrides.Gaol);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawGaol()
    {
        SettingsGrid.ChoiceRow(PerRole.SeatsActive ? "gaol:" : "Your gaol:", "##uwuwtgaol", Overrides.Gaol.Effective(editingSeat),
            v => Overrides.Gaol.Set(editingSeat, v), [(true, "Yes"), (false, "No")]);
        ImGui.SameLine();
        ImGui.TextDisabled("(never the main tank)");
    }
}
