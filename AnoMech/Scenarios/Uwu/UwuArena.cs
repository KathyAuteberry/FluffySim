using System.Numerics;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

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
        (7376536, 7373056, 4, Vector3.Zero),
        (7372736, 7372735, 4, Vector3.Zero),
    ];

    public static void Spawn(SimWorld world)
    {
        foreach (var (layout, gimmick, state, position) in Pieces)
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
}
