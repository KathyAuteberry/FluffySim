using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative;

// Nael turns to her target and leaps from where she stands: the client animates the jump, and the
// server moves her only once she has landed, short of the target. Teleporting her before the cast
// plays the jump on the spot.
public static class UcobRavenDive
{
    private const float LandsAfter = 0.76f;
    public const float LandsShortBy = 3.4f;

    public static void Leap(SimWorld world, SimEnemy? nael, SimCharacter target)
    {
        if (nael is null) return;
        var from = nael.Position with { Y = 0f };
        var to = target.Position with { Y = 0f };
        var facing = new Placement(from, nael.Rotation).Face(to);
        nael.KeepFacing(null);
        nael.SetRotation(facing.Rotation);
        nael.Cast(Actions.RavenDive, target);
        var landing = Landing(new(from.X, from.Z), new(to.X, to.Z));
        world.Events.Add(LandsAfter, () => nael.SetPosition(new Placement(new Vector3(landing.X, 0f, landing.Y), facing.Rotation)));
    }

    public static Vector2 Landing(Vector2 from, Vector2 target)
    {
        var way = target - from;
        return way.Length() <= LandsShortBy ? from : target - Vector2.Normalize(way) * LandsShortBy;
    }
}
