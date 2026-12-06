using System.Collections.Generic;
using AnoMech.Core.Game.Learn;

namespace AnoMech.Scenarios.DmuNative.Trine;

// Which half Wings of Destruction leaves safe, and who the later wing busters and Ultimate Embrace hit.
public static class DmuTrineLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Hits", "Safe"];

    public static LearnSheet Build(DmuTrineState state) => new(Columns,
    [
        new(9.15f, 12.87f, 0, ["Wings of Destruction", state.WingsCleaveLeft ? "West half" : "East half", state.WingsCleaveLeft ? "East half" : "West half"]),
        new(19.33f, 23.38f, 0, ["Wing busters", "Nearest and farthest player", "Everyone else"]),
        new(25.55f, 30.28f, 0, ["Ultimate Embrace", "Main tank, shared", "Off tank joins in"]),
    ]);
}
