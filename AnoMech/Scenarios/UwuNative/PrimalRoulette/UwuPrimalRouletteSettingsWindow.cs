using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.UwuNative.PrimalRoulette;

public sealed class UwuPrimalRouletteSettingsWindow
{
    private static readonly string[] OrderLabels =
        ["Random", "Garuda, Ifrit, Titan", "Ifrit, Garuda, Titan", "Titan, Ifrit, Garuda"];

    public UwuPrimalRouletteStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        var order = Overrides.FirstPrimal is { } first ? (int)first + 1 : 0;
        if (ImGui.Combo("Primal order##uwuprimalroulette", ref order, OrderLabels, OrderLabels.Length))
            Overrides.FirstPrimal = order == 0 ? null : (UwuPrimal)(order - 1);
    }
}
