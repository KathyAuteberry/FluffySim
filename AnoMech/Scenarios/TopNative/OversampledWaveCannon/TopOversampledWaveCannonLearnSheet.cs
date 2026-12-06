using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.OversampledWaveCannon.TopOversampledWaveCannonScenario;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Scenarios.TopNative.OversampledWaveCannon;

public static class TopOversampledWaveCannonLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(TopOversampledWaveCannonState state, PartyRole role)
    {
        var fires = WaveCannonCast + FiresAfterCast;
        var cleave = state.OmegaCleavesEast ? "east" : "west";
        LearnSheetRow monitor = state.MonitorRight.TryGetValue(role, out var right) && state.Monitors.Contains(role)
            ? new(MonitorsAt, fires, right ? StatusId.MonitorRight : StatusId.MonitorLeft,
                ["Oversampled Wave Cannon", right ? "Monitor (right)" : "Monitor (left)", $"Fires out of your {(right ? "right" : "left")} side at the nearest player"])
            : new(MonitorsAt, fires, 0, ["Oversampled Wave Cannon", "None", "Catch exactly one monitor shot"]);
        return new LearnSheet(Columns,
        [
            monitor,
            new(WaveCannonCast, fires, 0, ["Omega's cleave", "Everyone", $"Omega cleaves the {cleave} half"]),
        ]);
    }
}
