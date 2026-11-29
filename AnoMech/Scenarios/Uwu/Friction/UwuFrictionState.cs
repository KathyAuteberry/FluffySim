using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Uwu.Friction;

public sealed class UwuFrictionState
{
    // Where Friction leaves the Thermal Lows for the party to wake Garuda the Elemental way: the ST,
    // D1 and D2 each cleanse two stacks, charging Garuda three times. The fight has no other
    // starting point this late, so Waking Garuda starts from it for every strategy.
    public static readonly IReadOnlyDictionary<PartyRole, int> ThermalLowAfterFriction = new Dictionary<PartyRole, int>
    {
        [MainTank] = 1, [OffTank] = 2, [RegenHealer] = 1, [ShieldHealer] = 1,
        [MeleeDpsA] = 0, [MeleeDpsB] = 0, [PhysRangedDps] = 1, [CasterDps] = 1,
    };
    public const int ChargesAfterFriction = 3;

    public IReadOnlyList<PartyRole> FrictionTargets { get; }

    public UwuFrictionState(Rng rng)
    {
        FrictionTargets = [rng.NextRole(), rng.NextRole()];
        DiagnosticLog.Info($"[UwuFriction] Friction on {string.Join(", ", FrictionTargets)}.");
    }
}
