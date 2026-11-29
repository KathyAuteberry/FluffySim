using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu;

// Titan turns to his tank and fires five lines; woken, a second untelegraphed five bisect them.
public static class UwuTitanLandslides
{
    public const float FirstResolves = 2.19f;
    public const float SecondAt = 2.22f;
    public const float SecondResolves = 2.0f;

    public static void Cast(SimWorld world, SimEnemy? titan, SimCharacter? tank, SimEnemy?[] helpers, bool woken)
    {
        if (titan == null) return;
        titan.Face(tank);
        titan.Cast(woken ? Actions.LandslideBossAwakenedLethal : Actions.LandslideBossLethal);
        Fire(titan, helpers, Geometry.TitanLandslideOffsets.ToArray(), Actions.LandslideHelperLethal);
        if (woken) world.Events.Add(SecondAt, () => Fire(titan, helpers, Geometry.TitanLandslideAwakenOffsets.ToArray(), Actions.LandslideAwakenedLethal));
    }

    private static void Fire(SimEnemy titan, SimEnemy?[] helpers, float[] offsets, Core.EnemyActions.EnemyAction action)
    {
        for (var i = 0; i < offsets.Length; i++)
        {
            helpers[i]?.SetPosition(new Placement(titan.Position, titan.Rotation + offsets[i]));
            helpers[i]?.Cast(action);
        }
    }
}
