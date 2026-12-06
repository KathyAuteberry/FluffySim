using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.BlueScreen.TopBlueScreenScenario;

namespace AnoMech.Scenarios.TopNative.BlueScreen;

public static class TopBlueScreenLearnSheet
{
    private static readonly string[] Columns = ["Wave", "Your marker", "Means"];

    public static LearnSheet Build(TopBlueScreenState state, PartyRole role)
        => new(Columns, Enumerable.Range(0, TopBlueScreenState.Waves).Select(wave => state.Markers[wave].Contains(role)
            ? new LearnSheetRow(MarkersAt[wave], StacksAt[wave], 0, [$"Wave {wave + 1}", "Stack marker", "A stack on you: one marker per side"])
            : new LearnSheetRow(MarkersAt[wave], StacksAt[wave], 0, [$"Wave {wave + 1}", "None", "Join your side's stack"])).ToList());
}
