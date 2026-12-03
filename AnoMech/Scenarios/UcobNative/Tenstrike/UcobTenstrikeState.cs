using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.Tenstrike;

public sealed class UcobTenstrikeStateOverrides
{
    public PartyRole? Hatch { get; set; }
    public PartyRole? FirstEarthShaker { get; set; }
}

public sealed class UcobTenstrikeState
{
    public IReadOnlyList<PartyRole> Hatches { get; }
    public IReadOnlyList<PartyRole> Meteors { get; }
    public IReadOnlyList<PartyRole> FirstEarthShakers { get; }
    public IReadOnlyList<PartyRole> SecondEarthShakers { get; }

    public UcobTenstrikeState(Rng rng, UcobTenstrikeStateOverrides overrides)
    {
        Hatches = FirstIs(rng.Shuffle(PerRole.All), overrides.Hatch).Take(3).ToArray();
        Meteors =
        [
            .. rng.Shuffle(new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }),
            .. rng.Shuffle(new[] { RegenHealer, ShieldHealer }),
            .. rng.Shuffle(new[] { MainTank, OffTank }),
        ];
        var order = FirstIs(rng.Shuffle(PerRole.All), overrides.FirstEarthShaker).ToArray();
        FirstEarthShakers = order[..4];
        SecondEarthShakers = order[4..];
        DiagnosticLog.Info($"[UcobTenstrike] orbs {string.Join(", ", Hatches)}; first Earth Shakers {string.Join(", ", FirstEarthShakers)}.");
    }

    private static IEnumerable<PartyRole> FirstIs(IReadOnlyList<PartyRole> order, PartyRole? first)
        => first is { } role ? order.Where(r => r != role).Prepend(role) : order;
}
