using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.LalaPlanarTactics;

public sealed class LalaPlanarTacticsState
{
    public const float TileSize = 8f;
    public static readonly PartyRole[] Seats = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    // Quarter turns from the north-west corner (-8,-8); the south-east (8,8) corner was never seen missing.
    public static readonly int[] MissingCornerTurns = [0, 1, 3];
    private static readonly int[] StackCounts = [1, 2, 2, 3];

    public int MissingCorner { get; }
    public IReadOnlyList<Vector2> Mines { get; }
    public IReadOnlyDictionary<PartyRole, int> Stacks { get; }
    public IReadOnlyList<PartyRole> SurgeTargets { get; }
    public IReadOnlyDictionary<PartyRole, (int Multiplier, bool Clockwise)> Turns { get; }

    public LalaPlanarTacticsState(Rng rng, LalaPlanarTacticsStateOverrides overrides)
    {
        MissingCorner = MissingCornerTurns[overrides.MissingCorner ?? rng.Next(MissingCornerTurns.Length)];
        var missing = Turn(new Vector2(-TileSize, -TileSize), MissingCorner);
        Mines = [.. from x in new[] { -1, 0, 1 } from z in new[] { -1, 0, 1 }
            let tile = new Vector2(x, z) * TileSize where tile != missing select tile];
        var counts = rng.Shuffle(StackCounts);
        Stacks = Seats.Select((r, i) => (r, counts[i])).ToDictionary(p => p.r, p => p.Item2);
        SurgeTargets = [.. rng.Shuffle(Seats).Take(2)];
        Turns = Seats.ToDictionary(r => r, _ => (rng.NextBool() ? 5 : 3, rng.NextBool()));
        DiagnosticLog.Info($"[LalaPlanarTactics] Roll: missing={missing} stacks={string.Join(",", Stacks.Select(kv => $"{kv.Key}:{kv.Value}"))} surge={string.Join(",", SurgeTargets)}");
    }

    public static Vector2 Turn(Vector2 p, int quarterTurns)
    {
        for (var i = 0; i < ((quarterTurns % 4) + 4) % 4; i++) p = new Vector2(-p.Y, p.X);
        return p;
    }

    // Quarter turns of FFXIV rotation a Forward March is turned by: clockwise lowers the rotation.
    public int MarchQuarters(PartyRole role) => Turns[role].Clockwise ? -Turns[role].Multiplier : Turns[role].Multiplier;

    public static bool OnTile(Vector2 at, Vector2 tile) =>
        MathF.Abs(at.X - tile.X) < TileSize / 2f && MathF.Abs(at.Y - tile.Y) < TileSize / 2f;
}

// Null leaves a roll random.
public sealed class LalaPlanarTacticsStateOverrides
{
    public int? MissingCorner { get; set; }
}
