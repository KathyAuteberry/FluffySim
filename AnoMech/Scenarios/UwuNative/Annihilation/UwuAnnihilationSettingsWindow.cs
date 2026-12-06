using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.UwuNative.Annihilation;

public sealed class UwuAnnihilationSettingsWindow
{
    private static readonly string[] TitanLabels = ["Random", "South-west", "South-east"];

    public UwuAnnihilationStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        var titan = Overrides.TitanWest switch { true => 1, false => 2, _ => 0 };
        if (ImGui.Combo("Titan##uwuannihilation", ref titan, TitanLabels, TitanLabels.Length))
            Overrides.TitanWest = titan switch { 1 => true, 2 => false, _ => null };
    }
}
