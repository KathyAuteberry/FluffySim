using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

namespace AnoMech.Scenarios.AloaloNative.StaticePresentBox;

public sealed class StaticePresentBoxState
{
    public static readonly PartyRole[] Seats = StaticeTrickReloadState.Seats;
    public const float StaffRadius = 8f;
    public const float ClawRadius = 8f;
    public const float MissileRadius = 20f;
    public const float SpotRadius = 19f;

    // The lit triangle always holds the centre bomb; east with west and south-east with south-west
    // never come up. Angles of the claw spot and the two missile spots, in degrees from south,
    // counter-clockwise on the map.
    public static readonly (int A, int B, float Claw, float MissileA, float MissileB)[] Patterns =
    [
        (1, 2, -45f, -135f, 50f),
        (1, 5, 45f, 135f, -50f),
        (1, 3, -135f, 125f, -35f),
        (1, 4, 135f, -125f, 35f),
        (2, 3, -135f, 150f, -45f),
        (4, 5, 135f, -150f, 45f),
        (2, 4, 150f, 50f, -130f),
        (3, 5, -150f, -50f, 130f),
    ];

    public static readonly Vector2[] Staffs = [new(-StaffRadius, 0f), new(0f, StaffRadius), new(StaffRadius, 0f), new(0f, -StaffRadius)];

    public int Pattern { get; }
    public IReadOnlyList<int[]> Triangles { get; }
    public int LitBomb { get; }
    public bool ClawsOnX { get; }
    public bool MissilesOnX { get; }
    // Index 0 starts on the positive end of its axis.
    public IReadOnlyList<PartyRole> ClawPlayers { get; }
    public IReadOnlyList<PartyRole> MissilePlayers { get; }
    public PartyRole PairTarget { get; }

    public StaticePresentBoxState(Rng rng, StaticePresentBoxStateOverrides overrides)
    {
        Pattern = overrides.Pattern ?? rng.Next(Patterns.Length);
        var (a, b, _, _, _) = Patterns[Pattern];
        var rest = new[] { 1, 2, 3, 4, 5 }.Where(c => c != a && c != b).ToArray();
        Triangles = [[0, a, b], [.. rng.Shuffle(rest)]];
        LitBomb = Triangles[0][rng.Next(3)];
        ClawsOnX = overrides.ClawsOnX ?? rng.NextBool();
        MissilesOnX = overrides.MissilesOnX ?? rng.NextBool();
        var seats = rng.Shuffle(Seats);
        ClawPlayers = [seats[0], seats[1]];
        MissilePlayers = [seats[2], seats[3]];
        PairTarget = ClawPlayers[rng.Next(2)];
        DiagnosticLog.Info($"[StaticePresentBox] Roll: lit={a},{b} clawsOnX={ClawsOnX} missilesOnX={MissilesOnX} claws={string.Join(",", ClawPlayers)} missiles={string.Join(",", MissilePlayers)} pair={PairTarget}");
    }

    public IReadOnlyList<int> Bursting => Triangles[0];

    public Vector2 ClawStart(int claw) => Axis(ClawsOnX, claw == 0 ? ClawRadius : -ClawRadius);
    public Vector2 MissileStart(int missile) => Axis(MissilesOnX, missile == 0 ? MissileRadius : -MissileRadius);

    public Vector2 ClawSpot => OnRim(Patterns[Pattern].Claw);

    // Each missile player takes the spot farther from their own missile.
    public Vector2 MissileSpot(int missile)
    {
        var (_, _, _, ma, mb) = Patterns[Pattern];
        Vector2 first = OnRim(ma), second = OnRim(mb);
        var keepOrder = Vector2.Distance(MissileStart(0), first) + Vector2.Distance(MissileStart(1), second)
            >= Vector2.Distance(MissileStart(0), second) + Vector2.Distance(MissileStart(1), first);
        return (missile == 0) == keepOrder ? first : second;
    }

    public static Vector2 OnRim(float degrees, float radius = SpotRadius)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), MathF.Cos(radians)) * radius;
    }

    private static Vector2 Axis(bool onX, float along) => onX ? new Vector2(along, 0f) : new Vector2(0f, along);
}

// Null leaves a roll random.
public sealed class StaticePresentBoxStateOverrides
{
    public int? Pattern { get; set; }
    public bool? ClawsOnX { get; set; }
    public bool? MissilesOnX { get; set; }
}
