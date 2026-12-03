using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.HeavensfallIntermission;

public sealed class UcobHeavensfallStateOverrides
{
    public bool? FirstBurstOnTheCardinals { get; set; }
    public bool? SecondBurstOnTheCardinals { get; set; }
}

public sealed class UcobHeavensfallState
{
    public bool FirstBurstOnTheCardinals { get; }
    public bool SecondBurstOnTheCardinals { get; }
    public IReadOnlyList<PartyRole> FirstMeteors { get; }
    public IReadOnlyList<PartyRole> SecondMeteors { get; }
    // Nael dives whoever Twintania was on last.
    public PartyRole Tank => PartyRole.OffTank;

    public UcobHeavensfallState(Rng rng, UcobHeavensfallStateOverrides overrides)
    {
        FirstBurstOnTheCardinals = overrides.FirstBurstOnTheCardinals ?? rng.NextBool();
        SecondBurstOnTheCardinals = overrides.SecondBurstOnTheCardinals ?? rng.NextBool();
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstMeteors = order[..4];
        SecondMeteors = order[4..];
        DiagnosticLog.Info($"[UcobHeavensfall] first burst on {(FirstBurstOnTheCardinals ? "the cardinals and intercardinals" : "the slots between")}; cones {(FirstBurstOnTheCardinals == SecondBurstOnTheCardinals ? "repeat" : "change")}; first meteors on {string.Join(", ", FirstMeteors)}.");
    }
}
