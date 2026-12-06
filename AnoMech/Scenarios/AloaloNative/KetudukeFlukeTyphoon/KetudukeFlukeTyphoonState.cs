using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeTyphoon;

// The same layout in both retail runs. game8 shows a mirrored one too; UNVERIFIED, and without its
// tower map slots it is not built.
public sealed class KetudukeFlukeTyphoonState
{
    public const float Push = 20f;
    public const float BubbleTouch = 1.7f;
    public const float CrystalBurst = 8f;
    public const float TowerRadius = 4f;

    public static readonly Vector2[] Crystals = [new(-15f, 15f), new(-15f, -5f), new(-10f, -15f), new(-10f, 0f)];
    public static readonly int[] BubbledCrystals = [2, 3];
    public static readonly Vector2[] Bubbles =
    [
        new(-12.5f, 5.5f), new(-6.5f, -6.5f), new(-14f, -10.5f), new(10f, 2.5f),
        new(10f, -12.5f), new(-7.5f, 12.5f), new(14.5f, 12.5f), new(15f, -5f),
    ];
    public static readonly Vector2[] Towers = [new(10f, 15f), new(14f, 0f), new(10f, -15f), new(-14f, 0f)];

    public static IReadOnlyList<Vector2> CrystalsWhenTheyBurst =>
    [
        .. Enumerable.Range(0, Crystals.Length).Select(i =>
            BubbledCrystals.Contains(i) ? Crystals[i] + new Vector2(Push, 0f) : Crystals[i]),
    ];

    public KetudukeFlukeTyphoonState(Rng rng) => DiagnosticLog.Info("[KetudukeFlukeTyphoon] Fixed layout");
}
