using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.TeaNative.LivingLiquid;

public sealed class TeaLivingLiquidStateOverrides
{
    // Compass bearing of the open side of the tornado T, a multiple of 45; null = random.
    public int? FirstTornadoesOpenSide { get; set; } = null;

    // The tornado (0..2 = the T's relative W, E, S) that sits out Pressurize; null = random.
    internal int? FirstCalmTornado { get; set; }

    // Whether the first Embolus of the pair, the one aimed at Liquid Hand, comes from the T's
    // earlier tornado (W before E before S); null = random.
    internal bool? FirstHandOrbFromEarlier { get; set; }

    // Every doll's roll.
    internal DollRoll? DollRoll { get; set; }
}
