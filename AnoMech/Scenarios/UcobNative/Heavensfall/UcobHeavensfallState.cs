using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.Heavensfall;

public sealed class UcobHeavensfallStateOverrides
{
    public bool? FirstBurstOnTheCardinals { get; set; }
}

public sealed class UcobHeavensfallState
{
    public bool FirstBurstOnTheCardinals { get; }
    public bool SecondBurstOnTheCardinals => !FirstBurstOnTheCardinals;
    public IReadOnlyList<PartyRole> FirstMeteors { get; }
    public IReadOnlyList<PartyRole> SecondMeteors { get; }
    // Nael dives whoever Twintania was on last.
    public PartyRole Tank => PartyRole.OffTank;

    public UcobHeavensfallState(Rng rng, UcobHeavensfallStateOverrides overrides)
    {
        FirstBurstOnTheCardinals = overrides.FirstBurstOnTheCardinals ?? rng.NextBool();
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstMeteors = order[..4];
        SecondMeteors = order[4..];
        DiagnosticLog.Info($"[UcobHeavensfall] first burst on {(FirstBurstOnTheCardinals ? "the cardinals and intercardinals" : "the slots between")}; first meteors on {string.Join(", ", FirstMeteors)}.");
    }
}
