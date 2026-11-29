using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.WakingGaruda;

public sealed class UwuWakingGarudaState
{
    // Where Friction leaves the Thermal Lows when the party wakes Garuda the Elemental way. The
    // fight has no other starting point this late, so it stands in for every strategy.
    public static readonly IReadOnlyDictionary<PartyRole, int> ThermalLowAfterFriction = new Dictionary<PartyRole, int>
    {
        [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 1, [ShieldHealer] = 1,
        [MeleeDpsA] = 0, [MeleeDpsB] = 0, [PhysRangedDps] = 1, [CasterDps] = 1,
    };

    public IReadOnlyList<Vector3> SatinPlumes { get; }
    public IReadOnlyList<PartyRole> SatinPlumeTargets { get; }

    public UwuWakingGarudaState(Rng rng)
    {
        SatinPlumes = rng.Shuffle(SpinyPlume.UwuSpinyPlumeState.SatinPlumeSpots).Take(4).ToArray();
        SatinPlumeTargets = rng.Shuffle(PerRole.All).Take(4).ToArray();
        DiagnosticLog.Info($"[UwuWakingGaruda] Satin plumes at {string.Join(" ", SatinPlumes)}.");
    }
}
