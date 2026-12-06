using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeBlowingBubbles;

// An airy bubble rolling straight across the arena from its edge.
public sealed record AiryBubble(Vector2 Start, float Facing)
{
    public Vector2 Forward => new(MathF.Round(MathF.Sin(Facing), 4), MathF.Round(MathF.Cos(Facing), 4));
}

public sealed class KetudukeBlowingBubblesState
{
    public const float BubbleSpeed = 3.03f;
    public const float BubbleTouch = 2f;
    public static readonly PartyRole[] Seats = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    // The same sixteen in both retail runs: four per edge, every lane between them covered once.
    // UNVERIFIED: a mirrored set.
    public static readonly AiryBubble[] Bubbles =
    [
        .. new[] { 17.5f, 12.5f, -2.5f, -7.5f }.Select(z => new AiryBubble(new(19.6f, z), -MathF.PI / 2f)),
        .. new[] { 7.5f, 2.5f, -12.5f, -17.5f }.Select(z => new AiryBubble(new(-19.6f, z), MathF.PI / 2f)),
        .. new[] { 7.5f, 2.5f, -12.5f, -17.5f }.Select(x => new AiryBubble(new(x, 19.6f), MathF.PI)),
        .. new[] { 17.5f, 12.5f, -2.5f, -7.5f }.Select(x => new AiryBubble(new(x, -19.6f), 0f)),
    ];

    public IReadOnlyList<PartyRole> StackTargets { get; }

    public KetudukeBlowingBubblesState(Rng rng, KetudukeBlowingBubblesStateOverrides overrides)
    {
        StackTargets = overrides.StackTargets ?? [.. rng.Shuffle(Seats).Take(2)];
        DiagnosticLog.Info($"[KetudukeBlowingBubbles] Roll: stack={string.Join(",", StackTargets)}");
    }
}

// Null leaves a roll random.
public sealed class KetudukeBlowingBubblesStateOverrides
{
    public IReadOnlyList<PartyRole>? StackTargets { get; set; }
}
