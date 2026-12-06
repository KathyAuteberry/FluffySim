using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.TeaNative.AlexanderPrime;

// What the player's Wormhole Formation number and Enumeration mean, the same for every strat.
public static class TeaAlexanderPrimeLearnSheet
{
    public const float NumbersGivenAt = 132.45f;
    public const float EnumerationsGivenAt = 160.51f;
    public const float EnumerationsResolve = 165.64f;
    public static readonly float[] NumberHits = [141.90f, 143.37f, 146.13f, 147.60f, 150.38f, 151.85f, 154.61f, 156.08f];

    private static readonly string[] Columns = ["Mechanic", "Your marker", "Means"];

    public static LearnSheet Build(TeaAlexanderPrimeState state, PartyRole role)
    {
        var rows = new List<LearnSheetRow>();
        var number = state.Numbers.ToList().IndexOf(role) + 1;
        if (number > 0)
            rows.Add(new(NumbersGivenAt, NumberHits[number - 1], 0, ["Limit Cut", $"Number {number}", number % 2 == 1
                ? "Cruise Chaser warps behind you and slashes through you"
                : "Cruise Chaser charges at you from where he last slashed"]));
        if (state.Enumerations.Contains(role))
            rows.Add(new(EnumerationsGivenAt, EnumerationsResolve, 0, ["Enumeration", "Marked", "Exactly three must share it"]));
        return new LearnSheet(Columns, rows);
    }
}
