using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.UcobNative.HeavensfallTrio;

public enum UcobBoss { Nael, Bahamut, Twintania }

public sealed class UcobHeavensfallTrioStateOverrides
{
    public int? MiddleBearing { get; set; }
    public UcobBoss? Middle { get; set; }
    public bool? ClockwiseBursts { get; set; }
}

public sealed class UcobHeavensfallTrioState
{
    // The three bosses stand 45 degrees apart; clockwise order around this bearing.
    public int MiddleBearing { get; }
    public IReadOnlyList<UcobBoss> Clockwise { get; }
    public int NaelOffset => Offset(UcobBoss.Nael);
    public int NaelBearing => Bearing(UcobBoss.Nael);
    public PartyRole MegaflareDive { get; }
    public PartyRole TwistingDive { get; }
    public IReadOnlyList<PartyRole> Twisters { get; }
    public IReadOnlyList<float> Towers { get; }
    public IReadOnlyList<PartyRole> Puddles { get; }
    public float FirstBurst { get; }
    public int BurstDirection { get; }
    public IReadOnlyList<PartyRole> Hypernovas { get; }
    public PartyRole Fireball { get; }

    public UcobHeavensfallTrioState(Rng rng, UcobHeavensfallTrioStateOverrides overrides)
    {
        MiddleBearing = overrides.MiddleBearing ?? 45 * rng.Next(8);
        var order = rng.Shuffle(new[] { UcobBoss.Nael, UcobBoss.Bahamut, UcobBoss.Twintania }).ToList();
        if (overrides.Middle is { } middle)
        {
            order.Remove(middle);
            order.Insert(1, middle);
        }
        Clockwise = order;
        var targets = rng.Shuffle(PerRole.All).ToArray();
        (MegaflareDive, TwistingDive) = (targets[0], targets[1]);
        Twisters = rng.Shuffle(PerRole.All);
        // UNVERIFIED: that any eight of the sixteen slots can come up.
        Towers = rng.Shuffle(Enumerable.Range(0, 16)).Take(8).Select(i => i * 22.5f).ToArray();
        Puddles = rng.Shuffle(PerRole.All).Take(4).ToArray();
        FirstBurst = 22.5f * rng.Next(8);
        BurstDirection = (overrides.ClockwiseBursts ?? rng.NextBool()) ? 1 : -1;
        Hypernovas = rng.Shuffle(PerRole.All).Take(3).ToArray();
        Fireball = rng.NextObj(PerRole.All);
        DiagnosticLog.Info($"[UcobHeavensfallTrio] {string.Join(", ", Clockwise)} around {MiddleBearing}; towers {string.Join(", ", Towers)}; bursts from {FirstBurst} going {(BurstDirection > 0 ? "clockwise" : "counter-clockwise")}.");
    }

    public int Bearing(UcobBoss boss) => (MiddleBearing + Offset(boss) + 360) % 360;

    private int Offset(UcobBoss boss) => Clockwise[0] == boss ? -45 : Clockwise[1] == boss ? 0 : 45;
}
