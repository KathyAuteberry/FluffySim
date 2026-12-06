using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.DmuNative.Orchestra;

public sealed class DmuOrchestraSettingsWindow
{
    public DmuOrchestraStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        var second = Overrides.Second;
        if (ImGui.Checkbox("Second Orchestra (ST invulns, MT carries Flare Diffusion)", ref second)) Overrides.Second = second;
    }
}
