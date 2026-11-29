using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu;

// The upstream Ultima phase keeps an empty Name, so its scenarios have no menu prefix; native ones sit under "Ultima".
public sealed class UwuZone : IZone
{
    public static readonly UwuZone Instance = new();
    public static readonly Phase Garuda = new(Instance, "Garuda", 28, 544, UwuArena.Spawn);
    public static readonly Phase I1 = new(Instance, "I1", 28, 544, UwuArena.Spawn);
    public static readonly Phase Ifrit = new(Instance, "Ifrit", 26, 545, UwuArena.Spawn);
    public static readonly Phase Titan = new(Instance, "Titan", 29, 546, UwuArena.Spawn);
    public static readonly Phase Ultima = new(Instance, "", 95, 547);
    public static readonly Phase UltimaWeapon = new(Instance, "Ultima", 95, 547);

    public string Name => "The Weapon's Refrain";
    public uint TerritoryId => 777;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new WaymarkLayout("Default", UwuConstants.NaurWaymarks),
        new WaymarkLayout("Elemental", UwuConstants.ElementalWaymarks),
    ];

    public DutyInitData DutyInitData => UwuReplayData.DutyInitData;

    public void Run(SimWorld world)
    {
        world.EnforceArenaBoundary(UwuConstants.Geometry.ArenaRadius);
        world.StopNpcKnockbacksAt(UwuConstants.Geometry.NpcKnockbackStopRadius);
    }
}
