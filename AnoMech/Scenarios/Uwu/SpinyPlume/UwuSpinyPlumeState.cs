using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.SpinyPlume;

public sealed class UwuSpinyPlumeStateOverrides
{
    public PartyRole? MistralSongHealer { get; set; }
}

public sealed class UwuSpinyPlumeState
{
    public static readonly Vector3[] SatinPlumeSpots =
    [
        new(12, 0, 12), new(-12, 0, 12), new(12, 0, -12), new(-12, 0, -12),
        new(16, 0, 4), new(16, 0, -4), new(-16, 0, 4), new(-16, 0, -4),
        new(4, 0, 16), new(-4, 0, 16), new(4, 0, -16), new(-4, 0, -16),
    ];

    public PartyRole MistralSongHealer { get; }
    public IReadOnlyList<Vector3> SatinPlumes { get; }
    public IReadOnlyList<PartyRole> SatinPlumeTargets { get; }

    public UwuSpinyPlumeState(Rng rng, SimParty party, UwuSpinyPlumeStateOverrides overrides)
    {
        MistralSongHealer = overrides.MistralSongHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        SatinPlumes = rng.Shuffle(SatinPlumeSpots).Take(4).ToArray();
        SatinPlumeTargets = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UwuSpinyPlume] Mistral Song on {MistralSongHealer}; satin plumes at {string.Join(" ", SatinPlumes)}.");
    }
}
