using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;

namespace AnoMech.Scenarios.AloaloNative.KetudukeAngrySeas;

public sealed class KetudukeAngrySeasState
{
    public const float Push = 12f;

    // UNVERIFIED: one Hydrofall target per half, as in both retail runs.
    public IReadOnlyList<PartyRole> StackTargets { get; }

    public KetudukeAngrySeasState(Rng rng)
    {
        StackTargets = [KetudukeFlukeGaleState.NorthPair[rng.Next(2)], KetudukeFlukeGaleState.SouthPair[rng.Next(2)]];
        DiagnosticLog.Info($"[KetudukeAngrySeas] Roll: stack={string.Join(",", StackTargets)}");
    }
}
