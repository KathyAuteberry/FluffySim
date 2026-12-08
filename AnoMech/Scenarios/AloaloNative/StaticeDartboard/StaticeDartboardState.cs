using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

namespace AnoMech.Scenarios.AloaloNative.StaticeDartboard;

public enum Glitter { Forward, About, Left, Right }

public sealed class StaticeDartboardState
{
    public static readonly PartyRole[] Seats = StaticeTrickReloadState.Seats;
    public const float RingSplit = 12f;
    public static readonly Vector2 WestBalloon = new(-10f, 0f);
    public static readonly Vector2 EastBalloon = new(10f, 0f);

    public bool StackFirst { get; }
    public int SafeSlice { get; }
    public IReadOnlyList<bool> Misloads { get; }
    public PartyRole StackTarget { get; }
    public IReadOnlyList<int[]> Triangles { get; }
    public int LitBomb { get; }
    // Each round moves every corner bomb one corner clockwise; the centre bomb stays.
    public int DanceRounds { get; }
    public IReadOnlyList<PartyRole> BullsEyes { get; }
    public bool EastBalloonFirst { get; }
    public IReadOnlyDictionary<PartyRole, Glitter> Glitters { get; }

    public StaticeDartboardState(Rng rng, StaticeDartboardStateOverrides overrides)
    {
        StackFirst = overrides.StackFirst ?? rng.NextBool();
        SafeSlice = overrides.SafeSlice ?? 1 + rng.Next(6);
        Misloads = [.. Enumerable.Range(0, StaticeTrickReloadState.Loads).Select(i => StackFirst ? i == 0 || i == SafeSlice : i == SafeSlice || i == StaticeTrickReloadState.Loads - 1)];
        StackTarget = Seats[rng.Next(Seats.Length)];
        var outer = rng.Shuffle(new[] { 1, 2, 3, 4, 5 });
        Triangles = [[0, outer[0], outer[1]], [outer[2], outer[3], outer[4]]];
        LitBomb = overrides.LitBomb ?? rng.Next(StaticeTrickReloadState.Bombs.Length);
        DanceRounds = overrides.DanceRounds ?? (rng.NextBool() ? 3 : 4);
        BullsEyes = overrides.BullsEyes ?? [.. rng.Shuffle(Seats).Take(3)];
        EastBalloonFirst = overrides.EastBalloonFirst ?? rng.NextBool();
        Glitters = Seats.ToDictionary(r => r, _ => (Glitter)rng.Next(4));
        DiagnosticLog.Info($"[StaticeDartboard] Roll: stackFirst={StackFirst} slice={SafeSlice} lit={LitBomb} rounds={DanceRounds} bullsEyes={string.Join(",", BullsEyes)} eastFirst={EastBalloonFirst}");
    }

    public static int Danced(int bomb, int rounds) => bomb == 0 ? 0 : 1 + (bomb - 1 + rounds) % 5;
    public IEnumerable<Vector2> BurstsAt => Triangles.First(t => t.Contains(LitBomb)).Select(b => StaticeTrickReloadState.Bombs[Danced(b, DanceRounds)]);
    public Vector2 FirstBalloon => EastBalloonFirst ? EastBalloon : WestBalloon;
    public Vector2 SecondBalloon => EastBalloonFirst ? WestBalloon : EastBalloon;

    // Twelve 30° segments from south, counter-clockwise on the map: red, blue, yellow outside 12 y;
    // inside, the colours run one segment behind.
    public static int Colour(Vector2 at)
    {
        var degrees = (MathF.Atan2(at.X, at.Y) * 180f / MathF.PI + 360f) % 360f;
        var segment = (int)MathF.Floor(degrees / 30f) - (at.Length() < RingSplit ? 1 : 0);
        return ((segment % 3) + 3) % 3;
    }

    public static float Offset(Glitter glitter) => glitter switch
    {
        Glitter.Forward => 0f,
        Glitter.About => MathF.PI,
        Glitter.Left => MathF.PI / 2f,
        _ => -MathF.PI / 2f,
    };
}

// Null leaves a roll random.
public sealed class StaticeDartboardStateOverrides
{
    public bool? StackFirst { get; set; }
    public int? SafeSlice { get; set; }
    public int? LitBomb { get; set; }
    public int? DanceRounds { get; set; }
    public bool? EastBalloonFirst { get; set; }
    public PartyRole[]? BullsEyes { get; set; }
}
