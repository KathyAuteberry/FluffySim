using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.MarioKart;

public sealed class UwuMarioKartStateOverrides
{
    public int? Jump { get; set; }
    public PartyRole? GaolHealer { get; set; }
}

public sealed class UwuMarioKartState
{
    public static readonly int[] Cardinals = [0, 90, 180, 270];

    // Where Titan stood after Woken Titan, and the cardinal he jumps to now; never the same one.
    public int Start { get; }
    public int Jump { get; }
    public PartyRole GaolHealer { get; }

    public UwuMarioKartState(Rng rng, UwuMarioKartStateOverrides overrides)
    {
        Jump = overrides.Jump ?? rng.NextObj(Cardinals);
        Start = rng.NextObj(Cardinals.Where(c => c != Jump).ToArray());
        GaolHealer = overrides.GaolHealer ?? rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer);
        DiagnosticLog.Info($"[UwuMarioKart] Titan from {Start} jumps to {Jump}; gaol on {GaolHealer}.");
    }
}
