using System.Numerics;

namespace AnoMech.Scenarios.UwuNative;

// Titan's jump positions are easiest to write as if he landed north at (0,-14): local +X is the
// hole's side (`Side` = 1) or the other (-1), and the frame turns with the landing cardinal.
public readonly record struct UwuTitanFrame(int Cardinal, int Side)
{
    public const float LandingRadius = 14f;

    public Vector3 Titan => World(0, -LandingRadius);

    public Vector3 World(float x, float z)
    {
        var local = new Vector3(x * Side, 0, z);
        if (local.LengthSquared() < 1e-6f) return Vector3.Zero;
        var bearing = float.RadiansToDegrees(float.Atan2(local.X, -local.Z));
        return UwuSpawn.Polar(bearing + Cardinal, local.Length());
    }

    public Vector2 World2(float x, float z)
    {
        var w = World(x, z);
        return new Vector2(w.X, w.Z);
    }

    // A point `distance` from Titan, `degrees` off his line to the centre towards the hole's side.
    public Vector2 FromTitan(float degrees, float distance)
    {
        var a = float.DegreesToRadians(degrees);
        return World2(distance * float.Sin(a), -LandingRadius + distance * float.Cos(a));
    }
}
