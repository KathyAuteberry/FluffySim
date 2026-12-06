using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.Transition.TopTransitionScenario;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Scenarios.TopNative.Transition;

public static class TopTransitionLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(TopTransitionState state, PartyRole role)
    {
        var resolves = DebuffsAt + DebuffDuration;
        LearnSheetRow row = state.Debuffs[role] switch
        {
            SniperDebuff.Sniper => new(DebuffsAt, resolves, StatusId.SniperCannonFodder,
                ["Sniper Cannon", "Sniper Cannon Fodder", "A spread on you: nobody else near you"]),
            SniperDebuff.HighPowered => new(DebuffsAt, resolves, StatusId.HighPoweredSniperCannonFodder,
                ["Sniper Cannon", "High-powered Sniper Cannon Fodder", "A stack on you: share it with an unmarked player"]),
            _ => new(DebuffsAt, resolves, 0, ["Sniper Cannon", "None", "Share a High-powered stack"]),
        };
        return new LearnSheet(Columns, [row]);
    }
}
