using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.Midruda;

public sealed class UwuMidrudaStateOverrides
{
    // Index into UwuMidrudaState.CardinalPairs.
    public int? Sisters { get; set; }
}

public sealed class UwuMidrudaState
{
    // Compass bearings of the two sisters: Chirada first.
    public static readonly (int Chirada, int Suparna)[] CardinalPairs = [(0, 90), (0, 180), (0, 270), (90, 180), (90, 270), (180, 270)];

    public (int Chirada, int Suparna) Sisters { get; }
    // Chirada's target first.
    public IReadOnlyList<PartyRole> MistralSongTargets { get; }

    public UwuMidrudaState(Rng rng, UwuMidrudaStateOverrides overrides)
    {
        var pair = CardinalPairs[overrides.Sisters ?? rng.Next(CardinalPairs.Length)];
        Sisters = rng.NextBool() ? pair : (pair.Suparna, pair.Chirada);
        MistralSongTargets = rng.Shuffle(PerRole.All.Where(r => !r.IsTank())).Take(2).ToArray();
        DiagnosticLog.Info($"[UwuMidruda] Chirada at {Sisters.Chirada}, Suparna at {Sisters.Suparna}; Mistral Songs on {string.Join(", ", MistralSongTargets)}.");
    }
}
