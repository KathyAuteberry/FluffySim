
namespace AnoMech.Scenarios.UwuNative;

// The four Infernal Nails stand on an isosceles trapezium: the two "top" nails 45° apart, the
// "bottom" two 135° apart, one of each pair on a cardinal at 10y and the other on an
// intercardinal at 7√2y. `Rotation` is the top-left nail's bearing, a multiple of 45°.
public static class UwuNails
{
    public static readonly int[] Rotations = [0, 45, 90, 135, 180, 225, 270, 315];

    // Top-left, top-right, bottom-right, bottom-left.
    public static int[] Bearings(int rotation) => [rotation, Wrap(rotation + 45), Wrap(rotation + 135), Wrap(rotation + 270)];

    public static float Radius(int bearing) => bearing % 90 == 0 ? 10f : 7f * float.Sqrt(2f);

    // The trapezium's axis, from the centre through the middle of the top pair.
    public static float TopBearing(int rotation) => rotation + 22.5f;

    public static int Wrap(int bearing) => (bearing % 360 + 360) % 360;

}
