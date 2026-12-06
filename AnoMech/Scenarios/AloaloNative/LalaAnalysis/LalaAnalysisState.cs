using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.LalaAnalysis;

// Which side of a player is unseen: front, back, left or right of their facing.
public enum Unseen { Front, Back, Left, Right }

public sealed class LalaAnalysisState
{
    public const float TileSize = 8f;
    public const float PulseStep = 1.2f;
    public static readonly PartyRole[] Seats = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    // The two pulses snake through the outer two rows from opposite corners, the same in both runs.
    public static readonly Vector2[] NorthPath =
        [new(-16f, -16f), new(-8f, -16f), new(0f, -16f), new(8f, -16f), new(16f, -16f), new(16f, -8f), new(8f, -8f), new(0f, -8f), new(-8f, -8f), new(-16f, -8f)];
    public static readonly Vector2[] SouthPath = [.. NorthPath.Select(t => -t)];

    // Globe = (path, step); a globe radiates as its path's pulse crosses it. The two retail layouts.
    private static readonly (bool NorthPath, int Step)[][] Layouts =
    [
        [(true, 1), (false, 9)],
        [(false, 1), (true, 8)],
    ];

    public IReadOnlyList<(bool NorthPath, int Step)> Globes { get; }
    public IReadOnlyDictionary<PartyRole, Unseen> FirstUnseen { get; }
    public IReadOnlyDictionary<PartyRole, (int Multiplier, bool Clockwise)> Turns { get; }
    public LalaArcaneBlightState Blight { get; }

    public LalaAnalysisState(Rng rng, LalaAnalysisStateOverrides overrides)
    {
        Globes = Layouts[overrides.Layout ?? rng.Next(Layouts.Length)];
        var sides = rng.Shuffle(Enum.GetValues<Unseen>());
        FirstUnseen = Seats.Select((r, i) => (r, sides[i])).ToDictionary(p => p.r, p => p.Item2);
        Turns = Seats.ToDictionary(r => r, _ => (rng.NextBool() ? 5 : 3, rng.NextBool()));
        Blight = new LalaArcaneBlightState(rng, new());
        DiagnosticLog.Info($"[LalaAnalysis] Roll: globes={string.Join(",", Globes)} unseen={string.Join(",", FirstUnseen.Select(kv => $"{kv.Key}:{kv.Value}"))}");
    }

    public static Vector2 PathTile(bool north, int step) => (north ? NorthPath : SouthPath)[step];
    public Vector2 GlobeAt(int globe) => PathTile(Globes[globe].NorthPath, Globes[globe].Step);

    public static float Offset(Unseen side) => side switch
    {
        Unseen.Front => 0f,
        Unseen.Back => MathF.PI,
        Unseen.Left => MathF.PI / 2f,
        _ => -MathF.PI / 2f,
    };

    public static Unseen Turned(Unseen side, int multiplier, bool clockwise)
    {
        var quarters = ((int)Math.Round(Offset(side) / (MathF.PI / 2f)) + (clockwise ? -multiplier : multiplier)) % 4;
        return ((quarters + 4) % 4) switch { 0 => Unseen.Front, 1 => Unseen.Left, 2 => Unseen.Back, _ => Unseen.Right };
    }

    public Unseen SecondUnseen(PartyRole role) => Turned(FirstUnseen[role], Turns[role].Multiplier, Turns[role].Clockwise);

    public static bool SeesItUnseen(Vector2 at, float facing, Unseen side, Vector2 source)
    {
        var towards = source - at;
        if (towards.LengthSquared() < 0.01f) return true;
        var unseen = facing + Offset(side);
        var direction = new Vector2(MathF.Sin(unseen), MathF.Cos(unseen));
        return Vector2.Dot(Vector2.Normalize(towards), direction) >= MathF.Cos(MathF.PI / 4f);
    }

    // The facing that puts `source` square in the unseen quarter.
    public static float FacingFor(Vector2 at, Unseen side, Vector2 source)
    {
        var towards = source - at;
        return MathF.Atan2(towards.X, towards.Y) - Offset(side);
    }
}

// Null leaves a roll random.
public sealed class LalaAnalysisStateOverrides
{
    public int? Layout { get; set; }
}
