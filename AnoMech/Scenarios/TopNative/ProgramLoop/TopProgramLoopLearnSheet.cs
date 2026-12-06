using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.ProgramLoop.TopProgramLoopScenario;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Scenarios.TopNative.ProgramLoop;

public static class TopProgramLoopLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static float TetherGivenAt(int set) => set == 0 ? TethersAt : TowerTimes[set - 1] + BlasterAfterTower;

    public static LearnSheet Build(TopProgramLoopState state, PartyRole role)
    {
        var number = state.Numbers[role];
        var towerSet = number - 1;
        var tetherSet = Enumerable.Range(0, 4).First(set => TetherNumber(set) == number);
        var rows = new List<LearnSheetRow>
        {
            new(NumbersAt, TowerTimes[towerSet], StatusId.InLine[number - 1],
                ["Tower", $"Number {number}", $"Soak tower set {towerSet + 1}; stay out of the others"]),
            new(NumbersAt, TowerTimes[tetherSet] + BlasterAfterTower, 0,
                ["Blaster tether", $"Number {number}", $"Hold a tether through set {tetherSet + 1}"]),
        };
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
