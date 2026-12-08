using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

public sealed class UwuNativeZone : IZone
{
    public static readonly UwuNativeZone Instance = new();
    public static readonly Phase Garuda = new(Instance, "P1 Garuda", 28, 544, UwuArena.Spawn);
    public static readonly Phase I1 = new(Instance, "I1", 28, 544, UwuArena.Spawn);
    public static readonly Phase Ifrit = new(Instance, "P2 Ifrit", 26, 545, UwuArena.Spawn);
    public static readonly Phase Titan = new(Instance, "P3 Titan", 29, 546, UwuArena.Spawn);
    public static readonly Phase Ultima = new(Instance, "P4 The Ultima Weapon", 95, 547, UwuArena.SpawnForUltima);

    public bool IsFluffySimNative => true;
    public string Name => "The Weapon's Refrain";
    public uint TerritoryId => 777;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new WaymarkLayout("Elemental", UwuConstants.ElementalWaymarks),
        new WaymarkLayout("Default", UwuConstants.NaurWaymarks),
    ];

    public DutyInitData DutyInitData => UwuReplayData.DutyInitData with { HelperPool = default };

    public void Run(SimWorld world)
    {
        world.EnforceArenaBoundary(UwuConstants.Geometry.ArenaRadius);
        world.StopNpcKnockbacksAt(UwuConstants.Geometry.NpcKnockbackStopRadius);
    }
}
