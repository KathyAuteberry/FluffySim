using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Suppression;

public class UwuSuppressionState
{
    public readonly Rng Rng = Rng.Detached;

    public Placement LightPillarPlacement { get; set; } = new();

    public SimCharacter? PlayerLightPillar = null!;
    public SimCharacter?[] PlayerMistralSongs = new SimCharacter?[2];
    public SimCharacter?[] PlayerEruptions = new SimCharacter?[2];
    public SimCharacter? PlayerGaol = null!;
    public SimCharacter? PlayerFlamingCrush = null!;

    public SimTether? MesohighTether = null;
    public SimCharacter? MesohighHolder;
    public int MesohighThermalLowStacks;
    public EnemyActionCast? ChiradaMistralSong;
    public EnemyActionCast? SuparnaMistralSong;

    public const int SuppressionSpots = 6;
    // Which spread spot each non-tank takes.
    public int[] SuppressionSpotOrder { get; private init; } = [];

    public PartyRole ThermalLowHealer { get; }
    public uint[] AetherochemicalLasers { get; } = [];
    public IReadOnlyList<PartyRole>? FeatherRainTargets { get; }
    // Null rolls at the facing's own time.
    public PartyRole? GarudaFacing { get; }
    public PartyRole? LandslideBait { get; }

    public UwuSuppressionState(Rng rng, SimParty party, UwuSuppressionStateOverrides overrides)
    {
        Rng = rng;
        ThermalLowHealer = overrides.ThermalLowHealer ?? Rng.NextHealerRole();
        AetherochemicalLasers = overrides.Lasers?.ToArray()
            ?? Enumerable.Range(0, 3).Select(_ => Rng.NextObj(Lasers)).ToArray();
        FeatherRainTargets = overrides.FeatherRainTargets;
        GarudaFacing = overrides.GarudaFacing;
        LandslideBait = overrides.LandslideBait;

        if (overrides.Assignments is { Count: 6 } pinned)
        {
            PlayerLightPillar = party.Get(pinned[0]);
            PlayerMistralSongs = [party.Get(pinned[1]), party.Get(pinned[2])];
            PlayerEruptions = [party.Get(pinned[3]), party.Get(pinned[4])];
            PlayerGaol = party.Get(pinned[5]);
            PlayerFlamingCrush = party.Get(overrides.FlamingCrush ?? Rng.NextDpsRole());
            SuppressionSpotOrder = overrides.SuppressionSpotOrder ?? Rng.Shuffle(Enumerable.Range(0, SuppressionSpots).ToArray()).ToArray();
            return;
        }

        RoleList roles;
        var doOverride = !party.PlayerRole.IsTank() && overrides.Assignment != UwuSuppressionAssignment.Auto;

        if (doOverride)
        {
            roles = RoleList.AllExcept(Rng, party, [PartyRole.MainTank, PartyRole.OffTank, party.PlayerRole]);
        }
        else
        {
            roles = RoleList.AllExcept(Rng, party, [PartyRole.MainTank, PartyRole.OffTank]);
        }

        var index = 0;

        PlayerLightPillar = (doOverride && overrides.Assignment == UwuSuppressionAssignment.LightPillar) ? party.Player : roles.Get(index++);
        PlayerMistralSongs[0] = (doOverride && overrides.Assignment == UwuSuppressionAssignment.MistralSong) ? party.Player : roles.Get(index++);
        PlayerMistralSongs[1] = roles.Get(index++);
        PlayerEruptions[0] = (doOverride && overrides.Assignment == UwuSuppressionAssignment.Eruption) ? party.Player : roles.Get(index++);
        PlayerEruptions[1] = roles.Get(index++);
        PlayerGaol = (doOverride && overrides.Assignment == UwuSuppressionAssignment.Gaol) ? party.Player : roles.Get(index++);
        PlayerFlamingCrush = party.Get(overrides.FlamingCrush ?? Rng.NextDpsRole());
        SuppressionSpotOrder = overrides.SuppressionSpotOrder ?? Rng.Shuffle(Enumerable.Range(0, SuppressionSpots).ToArray()).ToArray();
    }

    private static readonly uint[] Lasers =
        [ActionId.AetherochemicalLaserCenter, ActionId.AetherochemicalLaserRight, ActionId.AetherochemicalLaserLeft];
}
