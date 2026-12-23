using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative;

public static class UcobNativeSpawn
{
    public static SimEnemy? Twintania(SimWorld world, Placement placement, bool visible = true)
        => Boss(world, BNpcBaseId.Twintania, BNpcNameId.Twintania, BNpcLayoutId.Twintania, placement, visible);

    public static SimEnemy? Nael(SimWorld world, Placement placement, bool visible = true)
        => Boss(world, BNpcBaseId.Nael, BNpcNameId.Nael, BNpcLayoutId.Nael, placement, visible);

    public static SimEnemy? BahamutPrime(SimWorld world, Placement placement, bool visible = true)
        => Boss(world, BNpcBaseId.BahamutPrime, BNpcNameId.BahamutPrime, BNpcLayoutId.BahamutPrime, placement, visible);

    // Golden Bahamut is Bahamut Prime under Lohs Daih.
    public static SimEnemy? GoldenBahamut(SimWorld world, Placement placement, bool golden)
        => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.BahamutPrime, BNpcNameId.BahamutPrime, Level, Targetable: golden,
            EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BahamutPrime,
            Placement: placement, Statuses: golden ? [new SpawnStatus(StatusId.LohsDaih, GoldenForm)] : null));

    private static SimEnemy? Boss(SimWorld world, uint baseId, uint nameId, uint layoutId, Placement placement, bool visible)
        => world.SpawnEnemy(new EnemySpawnConfig(baseId, nameId, Level, Targetable: visible, EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: visible ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown, LayoutId: layoutId, Placement: placement));

    public static SimEnemy? Oviform(SimWorld world, Placement placement) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId.Oviform, BNpcNameId.Oviform, Level, Targetable: false, EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.InvisibleHelper, LayoutId: BNpcLayoutId.Oviform, Placement: placement));

    public static SimEnemy? Dragon(SimWorld world, UcobDragon dragon, Placement placement)
    {
        var (baseId, nameId, layoutId) = dragon switch
        {
            UcobDragon.Firehorn => (BNpcBaseId.Firehorn, BNpcNameId.Firehorn, BNpcLayoutId.Firehorn),
            UcobDragon.Iceclaw => (BNpcBaseId.Iceclaw, BNpcNameId.Iceclaw, BNpcLayoutId.Iceclaw),
            UcobDragon.Thunderwing => (BNpcBaseId.Thunderwing, BNpcNameId.Thunderwing, BNpcLayoutId.Thunderwing),
            UcobDragon.TailOfDarkness => (BNpcBaseId.TailOfDarkness, BNpcNameId.TailOfDarkness, BNpcLayoutId.TailOfDarkness),
            _ => (BNpcBaseId.FangOfLight, BNpcNameId.FangOfLight, BNpcLayoutId.FangOfLight),
        };
        return world.SpawnEnemy(new EnemySpawnConfig(baseId, nameId, Level, Targetable: false, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilPopIn, LayoutId: layoutId, Placement: placement));
    }

    public static SimEnemy?[] Helpers(SimWorld world, int count) => Enumerable.Range(0, count)
        .Select(_ => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.BahamutPrime, Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
            LayoutId: BNpcLayoutId.BahamutHelper, Engaged: false)))
        .ToArray();

    // Meteor Stream's own casters. UNVERIFIED: its animation seems to hide whoever plays it, along with what they cast next.
    public static SimEnemy?[] MeteorHelpers(SimWorld world, int count) => Enumerable.Range(0, count)
        .Select(_ => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.NaelGeminus, BNpcNameId.NaelGeminus, Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
            LayoutId: BNpcLayoutId.NaelGeminus, Engaged: false)))
        .ToArray();

    public static SimEventObject? GroundObject(SimWorld world, uint eObjId, Vector3 position, uint arg = 0x520003,
        float lifetime = 0f, ushort state = 0) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = eObjId,
        Placement = new Placement(position with { Y = 0f }, 0f),
        Arg2 = arg,
        Lifetime = lifetime,
        TimelineState = state,
    });

    public static Vector3 Polar(float bearingDegrees, float radius) => Planar.AtBearing(bearingDegrees, radius);

    public static Vector2 Polar2(float bearingDegrees, float radius) => Planar.Flat(Planar.AtBearing(bearingDegrees, radius));

    public static Placement FacingCentre(Vector3 position) => new Placement(position, 0f).Face(Vector3.Zero);

    // The rotation that faces a compass bearing.
    public static float RotationFor(float bearingDegrees) => float.DegreesToRadians(180f - bearingDegrees);

    // Clockwise compass bearing of a spot: 0 north, 90 east.
    public static float Bearing(Vector3 position) => (float.RadiansToDegrees(float.Atan2(position.X, -position.Z)) + 360f) % 360f;

    public static Vector2 RotateFromNorth(Vector2 northRelative, float bearingDegrees)
    {
        var (sin, cos) = float.SinCos(float.DegreesToRadians(bearingDegrees));
        return new Vector2(northRelative.X * cos - northRelative.Y * sin, northRelative.X * sin + northRelative.Y * cos);
    }
}

public enum UcobDragon { Firehorn, Iceclaw, Thunderwing, TailOfDarkness, FangOfLight }
