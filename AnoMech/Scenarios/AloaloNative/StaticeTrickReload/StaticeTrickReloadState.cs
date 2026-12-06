using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

public sealed class StaticeTrickReloadState
{
    public static readonly PartyRole[] Seats = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];
    public const int Loads = 8;
    public const float SliceRadius = 12f;

    // Bomb 0 is the centre, 1-5 the pentagon's north, east, south-east, south-west and west corners.
    public static readonly Vector2[] Bombs =
        [Vector2.Zero, new(0f, -15f), new(14.27f, -4.64f), new(8.82f, 12.14f), new(-8.82f, 12.14f), new(-14.27f, -4.64f)];

    // A misload on the first load means stack first; the other misload's place numbers the safe slice.
    public bool StackFirst { get; }
    public int SafeSlice { get; }
    public IReadOnlyList<bool> Misloads { get; }
    public PartyRole StackTarget { get; }
    // The bombs tether in two triangles, each a loop; one holds the centre bomb.
    public IReadOnlyList<int[]> Triangles { get; }
    public int LitBomb { get; }

    public StaticeTrickReloadState(Rng rng, StaticeTrickReloadStateOverrides overrides)
    {
        StackFirst = overrides.StackFirst ?? rng.NextBool();
        SafeSlice = overrides.SafeSlice ?? 1 + rng.Next(6);
        Misloads = [.. Enumerable.Range(0, Loads).Select(i => StackFirst ? i == 0 || i == SafeSlice : i == SafeSlice || i == Loads - 1)];
        StackTarget = Seats[rng.Next(Seats.Length)];
        var outer = rng.Shuffle(new[] { 1, 2, 3, 4, 5 });
        Triangles = [[0, outer[0], outer[1]], [outer[2], outer[3], outer[4]]];
        LitBomb = overrides.LitBomb ?? rng.Next(Bombs.Length);
        DiagnosticLog.Info($"[StaticeTrickReload] Roll: stackFirst={StackFirst} slice={SafeSlice} triangles={string.Join("|", Triangles.Select(t => string.Join(",", t)))} lit={LitBomb}");
    }

    public IReadOnlyList<int> Bursting => Triangles.First(t => t.Contains(LitBomb));

    // Slice 1 points north, the rest follow clockwise.
    public static float SliceFacing(int slice) => MathF.PI - (slice - 1) * MathF.PI / 3f;
    public static Vector2 SliceAt(int slice) => new Vector2(MathF.Sin(SliceFacing(slice)), MathF.Cos(SliceFacing(slice))) * SliceRadius;
}

// Null leaves a roll random.
public sealed class StaticeTrickReloadStateOverrides
{
    public bool? StackFirst { get; set; }
    public int? SafeSlice { get; set; }
    public int? LitBomb { get; set; }
}
