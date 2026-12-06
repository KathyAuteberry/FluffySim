using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.PartySynergy;

public static class TopPartySynergyLearnSheet
{
    public const float SymbolsAt = 7.93f;
    public const float StackMarkersAt = 22.63f;
    public const float OpticalLaserAt = 21.5f;
    public const float GlitchEndsAt = SymbolsAt + 27f;
    public const float StacksAt = 33f;

    private static readonly string[] Symbols = ["Cross", "Square", "Circle", "Triangle"];
    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(TopPartySynergyState state, PartyRole role)
    {
        var index = Array.IndexOf(state.Order.List, role);
        var partner = state.Order.List[index ^ 1];
        var far = state.Glitch == GlitchType.Far;
        var rows = new List<LearnSheetRow>
        {
            new(SymbolsAt, OpticalLaserAt, 0, ["Symbols", Symbols[index / 2], $"Your partner is {PartyLayout.Full.Label(partner)}: spread as a pair"]),
            new(SymbolsAt, GlitchEndsAt, state.Glitch.StatusId, far
                ? ["Glitch", "Remote Glitch", "Keep far from your partner"]
                : ["Glitch", "Mid Glitch", "Keep a middle distance from your partner"]),
        };
        if (state.Stacks.List.Contains(role))
            rows.Add(new(StackMarkersAt, StacksAt, 0, ["Stacks", "Stack marker", "One stack per group: never two in one"]));
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
