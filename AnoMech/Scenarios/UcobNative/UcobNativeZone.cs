using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative;

public sealed class UcobNativeZone : IZone
{
    public static readonly UcobNativeZone Instance = new();
    public static readonly Phase Twintania = new(Instance, "P1 Twintania", 2, 173);
    public static readonly Phase Heavensfall = new(Instance, "I1", 21, 199);
    public static readonly Phase Nael = new(Instance, "P2 Nael", 21, 199);
    public static readonly Phase Bahamut = new(Instance, "P3 Bahamut", 30, 238);
    public static readonly Phase Adds = new(Instance, "P4 Adds", 31, 238,
        init: world => world.Events.Add(DeathWallBeatAt, () => Instance.addsFloor?.PlayBeat(4, 8)));
    public static readonly Phase GoldenBahamut = new(Instance, "P5 Golden Bahamut", 32, 499,
        init: world => world.Events.Add(DeathWallBeatAt, () => Instance.goldenFloor?.PlayBeat(4, 8)));

    public const ushort GoldenBahamutTransitionBgm = 517;

    // A beat only lands once the SharedGroup has attached, about 1s after the spawn.
    private const float DeathWallBeatAt = 1f;

    private SimEventObject? addsFloor;
    private SimEventObject? goldenFloor;
    private SimEventObject? heavensfallFloor;
    private SimEventObject? heavensfallPillar;

    public bool IsFluffySimNative => true;
    public string Name => "The Unending Coil of Bahamut";
    public uint TerritoryId => 733;
    public Vector3 Origin => Vector3.Zero;

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new WaymarkLayout("Elemental", ElementalWaymarks),
        new WaymarkLayout("Aether Markers", UcobConstants.AetherWaymarks),
    ];

    public DutyInitData DutyInitData => UcobReplayData.DutyInitData with { HelperPool = default };

    // The arena's SharedGroups are bound to EObjs; unbound, they keep the layout's look before the pull.
    public void Run(SimWorld world)
    {
        world.EnforceArenaBoundary(Geometry.ArenaRadius);
        world.StopNpcKnockbacksAt(Geometry.NpcKnockbackStopRadius);
        var deathWall = SpawnArena(world, UcobConstants.ArenaLayoutId.DeathWall, 0x6BF5D1, 1);
        goldenFloor = SpawnArena(world, UcobConstants.ArenaLayoutId.P5Arena, 0x6D0597, 1);
        addsFloor = SpawnArena(world, UcobConstants.ArenaLayoutId.Piece1, 0x6D0616, 1);
        heavensfallFloor = SpawnArena(world, UcobConstants.ArenaLayoutId.Piece2, 0x6B6DD9, 4);
        SpawnArena(world, UcobConstants.ArenaLayoutId.Piece3, 0x6B6DBB, 1);
        heavensfallPillar = SpawnArena(world, UcobConstants.ArenaLayoutId.Piece4, 0x6B6CB2, 1);
        world.Events.Add(DeathWallBeatAt, () => deathWall?.PlayBeat(4, 8));
    }

    public const float PillarGoneAfter = 11.05f;

    // The Heavensfall pillar from its fall to its collapse, timed from the knockback's hit.
    public void DropHeavensfallPillar(SimWorld world, float hitAt)
    {
        Beat(-0.09f, 4, 8);
        world.Events.Add(hitAt + 0.1f, () => heavensfallFloor?.EObjSetState(2, 0));
        Beat(0.4f, 16, 32);
        Beat(3.9f, 64, 128);
        Beat(5.7f, 256, 512);
        Beat(7.5f, 1024, 2048);
        Beat(9.3f, 4096, 8192);
        Beat(PillarGoneAfter, 16384, 32768);
        world.Events.Add(hitAt + PillarGoneAfter, () => heavensfallFloor?.EObjSetState(1, 0));
        world.Events.Add(hitAt + 14f, () => heavensfallPillar?.EObjSetState(1, 0));

        void Beat(float after, uint state, uint mask) => world.Events.Add(hitAt + after, () => heavensfallPillar?.PlayBeat(state, mask));
    }

    private static SimEventObject? SpawnArena(SimWorld world, uint layoutId, uint gimmickId, ushort timelineState)
        => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.Arena,
            Placement = new Placement(Vector3.Zero, 0f),
            TargetableStatus = 5,
            LayoutId = layoutId,
            GimmickId = gimmickId,
            TimelineState = timelineState,
        });
}
