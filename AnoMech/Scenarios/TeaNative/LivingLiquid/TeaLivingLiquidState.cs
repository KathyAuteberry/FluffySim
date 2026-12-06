using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TeaNative.TeaConstants;

namespace AnoMech.Scenarios.TeaNative.LivingLiquid;

// Per-run randomization: the tornado T on any of the eight 45° orientations, which two tornadoes
// Pressurize and which Embolus aims where, and how fast each doll comes down.
public sealed class TeaLivingLiquidState
{
    public TeaLivingLiquidScenarioObjects Objects { get; } = new();
    public TornadoT FirstTornadoes { get; }
    public int FirstCalmTornado { get; }
    public bool FirstHandOrbFromEarlier { get; }
    // Doll k's, by TeaLivingLiquidState.DollBearings[k]; empty on a peer.
    public IReadOnlyList<DollRoll> DollRolls { get; }

    public static readonly float[] DollBearings = [337.5f, 247.5f, 157.5f, 67.5f];

    public TeaLivingLiquidState(Rng rng, TeaLivingLiquidStateOverrides overrides)
    {
        FirstTornadoes = new TornadoT(overrides.FirstTornadoesOpenSide ?? rng.NextInt(8) * 45);
        FirstCalmTornado = overrides.FirstCalmTornado ?? rng.NextInt(3);
        FirstHandOrbFromEarlier = overrides.FirstHandOrbFromEarlier ?? rng.NextBool();
        DollRolls = DollBearings.Select(_ => overrides.DollRoll ?? new DollRoll(Percentile(rng), Percentile(rng), Percentile(rng), Percentile(rng))).ToList();
    }

    private static float Percentile(Rng rng) => 0.1f + 0.8f * rng.NextSingle();

    // A peer's shadow of the host's roll: nothing rolled.
    private TeaLivingLiquidState(int firstOpenSide, int firstCalm, bool firstHandOrb)
    {
        FirstTornadoes = new TornadoT(firstOpenSide);
        FirstCalmTornado = firstCalm;
        FirstHandOrbFromEarlier = firstHandOrb;
        DollRolls = [];
    }

    public static TeaLivingLiquidState? FromNetworkReplay(int firstOpenSide, int firstCalm, bool firstHandOrb)
    {
        if (!IsOpenSide(firstOpenSide) || firstCalm is < 0 or > 2) return null;
        return new(firstOpenSide, firstCalm, firstHandOrb);
    }

    private static bool IsOpenSide(int degrees) => degrees is >= 0 and < 360 && degrees % 45 == 0;
}
