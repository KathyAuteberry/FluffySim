using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

// The arena pieces the duty spawns at zone-in and at every wipe reset of the primal phases.
public static class UwuArena
{
    private static readonly (uint Layout, uint Gimmick, ushort State, Vector3 Position)[] Pieces =
    [
        (EObjId.ArenaLayoutId, 7538258, 1, new(0.16f, 0f, 1.4434f)),
        (7401501, 7237755, 4, Vector3.Zero),
        (7401500, 7237756, 4, Vector3.Zero),
        (7401499, 7237753, 4, Vector3.Zero),
        (7401498, 7237754, 4, Vector3.Zero),
        (UltimaChargeLayout, 7373056, 4, Vector3.Zero),
        (TitanRingLayout, 7372735, 4, Vector3.Zero),
    ];

    // Named for the multiplayer asset allowlist, which only lets a peer spawn layouts it can find
    // in a public field whose name says LayoutId.
    public static readonly uint[] PieceLayoutIds = [.. Pieces.Select(p => p.Layout)];

    // The ring that shrinks Titan's arena, on each jumping Geocrush as it starts.
    private const uint TitanRingLayout = 7372736;

    // Lights up when Ultima starts charging its last Ultima.
    private const uint UltimaChargeLayout = 7376536;

    // Retail's zone-in director data. The Ultima scenarios change it to reveal their arena, and a
    // later run doesn't reload the zone, so every primal phase puts it back.
    private const byte ZoneInArena = 64;

    public static void Spawn(SimWorld world)
    {
        Natives.Director.SetDirectorData(1, 0, [ZoneInArena]);
        SpawnPieces(world, Pieces);
    }

    // The Ultima scenarios spawn the floor piece themselves. The rest still exist in the duty, and
    // without them Titan's ring keeps the shrunken edge a Titan scenario left on the layout; retail
    // resets the ring at a wipe with this beat.
    public static void SpawnForUltima(SimWorld world)
    {
        SpawnPieces(world, Pieces[1..]);
        Piece(world, TitanRingLayout)?.PlayBeat(4, 8);
        EndUltimaCharge(world);
    }

    public static void SpawnUltimaFloor(SimWorld world) => SpawnPieces(world, Pieces[..1]);

    private static void SpawnPieces(SimWorld world, (uint Layout, uint Gimmick, ushort State, Vector3 Position)[] pieces)
    {
        foreach (var (layout, gimmick, state, position) in pieces)
            world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.Arena,
                Placement = new(position, 0),
                TargetableStatus = 5,
                LayoutId = layout,
                GimmickId = gimmick,
                TimelineState = state,
            });
    }

    public static void ShrinkArenaTo16(SimWorld world) => Piece(world, TitanRingLayout)?.PlayBeat(1, 2);

    public static void ShrinkArenaTo12(SimWorld world) => Piece(world, TitanRingLayout)?.PlayBeat(16, 32);

    public static void StartUltimaCharge(SimWorld world) => Piece(world, UltimaChargeLayout)?.PlayBeat(1, 2);

    public static void EndUltimaCharge(SimWorld world) => Piece(world, UltimaChargeLayout)?.PlayBeat(4, 8);

    private static SimEventObject? Piece(SimWorld world, uint layout)
        => world.Children.OfType<SimEventObject>().FirstOrDefault(o => o.SpawnConfig.LayoutId == layout);
}
