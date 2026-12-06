using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.Pantokrator.TopPantokratorScenario;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Scenarios.TopNative.Pantokrator;

public static class TopPantokratorLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static float Resolve(int round) => FirstResolve + ResolveInterval * round;

    public static LearnSheet Build(TopPantokratorState state, PartyRole role)
    {
        var number = state.Numbers[role];
        var beamRound = Array.IndexOf(BeamNumbers, number);
        var rows = new List<LearnSheetRow>
        {
            new(NumbersAt, Resolve(number - 1), StatusId.InLine[number - 1],
                ["Guided Missile Kyrios", $"Number {number}", "A circle drops on you: be away from the others"]),
            new(NumbersAt, Resolve(beamRound), StatusId.CondensedWaveCannon[number - 1],
                ["Condensed Wave Cannon Kyrios", $"Number {number}", "A line from the middle to you: nobody else in it"]),
        };
        if (state.FirstWaveCannon.Contains(role))
            rows.Add(new(FirstWaveCannonMarkers, FirstWaveCannon, 0, ["Wave Cannon Kyrios", "Marked", "A line on you: point it away from the party"]));
        else if (state.SecondWaveCannon.Contains(role))
            rows.Add(new(SecondWaveCannonMarkers, SecondWaveCannon, 0, ["Wave Cannon Kyrios", "Marked", "A line on you: point it away from the party"]));
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
