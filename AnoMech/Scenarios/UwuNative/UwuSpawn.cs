using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

public static class UwuSpawn
{
    public static SimEnemy? Garuda(SimWorld world, Placement placement, int charges = 0, bool targetable = true) => Boss(world, BNpcBaseId.Garuda, BNpcNameId.Garuda,
        BNpcLayoutId.Garuda, placement, SpawnVisibility.Visible, targetable,
        charges > 0 ? [new SpawnStatus(StatusId.AetheriallyCharged, (ushort)charges)] : null);

    public static SimEnemy? Ifrit(SimWorld world, Placement placement, SpawnVisibility visibility = SpawnVisibility.Visible)
        => Boss(world, BNpcBaseId.Ifrit, BNpcNameId.Ifrit, BNpcLayoutId.Ifrit, placement, visibility, targetable: false);

    public static SimEnemy? Titan(SimWorld world, Placement placement, bool targetable = true) => Boss(world, BNpcBaseId.Titan, BNpcNameId.Titan,
        BNpcLayoutId.Titan, placement, SpawnVisibility.Visible, targetable);

    // Statuses the boss carries from earlier in the fight ride on the spawn packet: one added
    // before the client has the actor never reaches it.
    private static SimEnemy? Boss(SimWorld world, uint baseId, uint nameId, uint layoutId, Placement placement, SpawnVisibility visibility, bool targetable,
        SpawnStatus[]? statuses = null)
        => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, LayoutId: layoutId, Level: 70,
            Targetable: targetable, EnemyList: EnemyListMode.Always, Visibility: visibility, Placement: placement,
            Statuses: statuses));

    public static SimEnemy? IfritClone(SimWorld world, Placement placement) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.Ifrit, NameId: BNpcNameId.Ifrit, LayoutId: BNpcLayoutId.Ifrit, Level: 70, Targetable: false,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, Placement: placement));

    public static SimEnemy? Sister(SimWorld world, bool chirada, Placement placement) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.SuparnaChirada, NameId: chirada ? BNpcNameId.Chirada : BNpcNameId.Suparna,
        LayoutId: chirada ? BNpcLayoutId.Chirada : BNpcLayoutId.Suparna, Level: 70, Targetable: false,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, Placement: placement));

    public static SimEnemy? Add(SimWorld world, uint baseId, uint nameId, uint layoutId, Placement placement, bool targetable = true)
        => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, LayoutId: layoutId, Level: 70,
            Targetable: targetable, EnemyList: targetable ? EnemyListMode.Always : EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
            Placement: placement));

    public static SimEnemy?[] Helpers(SimWorld world, int count) => Enumerable.Range(0, count)
        .Select(_ => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Dummy, NameId: BNpcNameId.Dummy,
            LayoutId: BNpcLayoutId.Dummy, Level: 1, Targetable: false, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper, Engaged: false, Placement: new Placement(Vector3.Zero, 0))))
        .ToArray();

    public static SimEventObject? Puddle(SimWorld world, uint eObjId, Vector3 position) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = eObjId,
        Placement = new(position, 0),
        Arg2 = 5242883,
    });

    // Scenario-local position `radius` out on a compass bearing (0 = north, 90 = east).
    public static Vector3 Polar(float bearingDegrees, float radius)
    {
        var a = float.DegreesToRadians(bearingDegrees);
        return new Vector3(radius * float.Sin(a), 0, -radius * float.Cos(a));
    }

    public static float FacingCentre(Vector3 position) => float.Atan2(-position.X, -position.Z);
}
