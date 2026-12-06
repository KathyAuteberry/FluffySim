using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

namespace AnoMech.Scenarios.AloaloNative.StaticePinwheel;

public sealed class StaticePinwheelState
{
    public static readonly PartyRole[] Seats = StaticeTrickReloadState.Seats;
    public const int Walls = 3;
    public const int WallSteps = 12;
    public const float WallStepDegrees = 10f;
    public const float WallInner = 8f;
    public const float WallLength = 12f;
    public const float WallHalfWidth = 2.5f;

    // The homing pattern sits in the inner ring on the colour it cancels: red, blue, yellow.
    public static readonly Vector2[] HomingSpots = [new(6.36f, 6.36f), new(2.33f, -8.69f), new(-8.69f, 2.33f)];

    // The three walls start 120° apart, on a multiple of 30°.
    public int WallOffset { get; }
    public bool Clockwise { get; }
    public int Forbidden { get; }
    public IReadOnlyList<PartyRole> BullsEyes { get; }
    public IReadOnlyList<PartyRole> SpreadPlayers { get; }
    public PartyRole PairTarget { get; }

    public StaticePinwheelState(Rng rng, StaticePinwheelStateOverrides overrides)
    {
        WallOffset = overrides.WallOffset ?? 30 * rng.Next(4);
        Clockwise = overrides.Clockwise ?? rng.NextBool();
        Forbidden = overrides.Forbidden ?? rng.Next(3);
        BullsEyes = [.. rng.Shuffle(Seats).Take(2)];
        var seats = rng.Shuffle(Seats);
        SpreadPlayers = [seats[0], seats[1]];
        PairTarget = seats[2 + rng.Next(2)];
        DiagnosticLog.Info($"[StaticePinwheel] Roll: offset={WallOffset} clockwise={Clockwise} forbidden={Forbidden} bullsEyes={string.Join(",", BullsEyes)} spreads={string.Join(",", SpreadPlayers)} pair={PairTarget}");
    }

    public IEnumerable<PartyRole> NonSpreadPlayers => Seats.Where(r => !SpreadPlayers.Contains(r));

    public float WallDegrees(int wall, int step) => WallOffset + wall * 120f + step * WallStepDegrees * (Clockwise ? -1f : 1f);

    public bool Scorches(Vector2 at, int step, float reach = 0f)
    {
        for (var wall = 0; wall < Walls; wall++)
        {
            var radians = WallDegrees(wall, step) * MathF.PI / 180f;
            var direction = new Vector2(MathF.Sin(radians), MathF.Cos(radians));
            var along = Vector2.Dot(at, direction) - WallInner;
            var across = MathF.Abs(at.X * direction.Y - at.Y * direction.X);
            if (along >= -reach && along <= WallLength + reach && across <= WallHalfWidth + reach) return true;
        }
        return false;
    }
}

// Null leaves a roll random.
public sealed class StaticePinwheelStateOverrides
{
    public int? WallOffset { get; set; }
    public bool? Clockwise { get; set; }
    public int? Forbidden { get; set; }
}
