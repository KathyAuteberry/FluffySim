using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UwuNative.Friction;

public sealed class UwuFrictionStateOverrides
{
    public PartyRole? MistralSongHealer { get; set; }
}

public sealed class UwuFrictionState
{
    public static readonly Vector3[] SatinPlumeSpots =
    [
        new(12, 0, 12), new(-12, 0, 12), new(12, 0, -12), new(-12, 0, -12),
        new(16, 0, 4), new(16, 0, -4), new(-16, 0, 4), new(-16, 0, -4),
        new(4, 0, 16), new(-4, 0, 16), new(4, 0, -16), new(-4, 0, -16),
    ];

    // Where Friction leaves the Thermal Lows for the party to wake Garuda the Elemental way: the ST,
    // D1 and D2 each cleanse two stacks, charging Garuda three times. The fight has no other
    // starting point this late, so Waking Garuda starts from it for every strategy.
    public static readonly IReadOnlyDictionary<PartyRole, int> ThermalLowAfterFriction = new Dictionary<PartyRole, int>
    {
        [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 1, [ShieldHealer] = 1,
        [MeleeDpsA] = 0, [MeleeDpsB] = 0, [PhysRangedDps] = 1, [CasterDps] = 1,
    };
    public const int ChargesAfterFriction = 3;

    public PartyRole MistralSongHealer { get; }
    public IReadOnlyList<Vector3> SatinPlumes { get; }
    public IReadOnlyList<PartyRole> SatinPlumeTargets { get; }
    public IReadOnlyList<PartyRole> FrictionTargets { get; }

    public UwuFrictionState(Rng rng, UwuFrictionStateOverrides overrides)
    {
        MistralSongHealer = overrides.MistralSongHealer ?? rng.NextObj(RegenHealer, ShieldHealer);
        SatinPlumes = rng.Shuffle(SatinPlumeSpots).Take(4).ToArray();
        SatinPlumeTargets = rng.Shuffle(PerRole.All).Take(4).ToArray();
        FrictionTargets = [rng.NextRole(), rng.NextRole()];
        DiagnosticLog.Info($"[UwuFriction] Mistral Song on {MistralSongHealer}; satin plumes at {string.Join(" ", SatinPlumes)}; Friction on {string.Join(", ", FrictionTargets)}.");
    }
}
