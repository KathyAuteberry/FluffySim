using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeStrewnBubbles;

// One strewn-bubble line: a 20 × 10 y half column fired inward from the arena edge.
public sealed record BubbleLine(Vector2 Origin, float Facing);

public sealed class KetudukeStrewnBubblesState
{
    public static readonly PartyRole[] NorthPair = [MainTank, PhysRangedDps];
    public static readonly PartyRole[] SouthPair = [RegenHealer, MeleeDpsA];

    // The ±5 column the north half's first lines take; the south half's first lines take the other.
    public float NorthFirstCentreColumn { get; }
    public bool CircleFirst { get; }
    // game8: the lines can also come from east and west. UNVERIFIED in retail.
    public bool Sideways { get; }
    public IReadOnlyList<PartyRole> StackTargets { get; }

    public KetudukeStrewnBubblesState(Rng rng, KetudukeStrewnBubblesStateOverrides overrides)
    {
        NorthFirstCentreColumn = (overrides.NorthFirstEast ?? rng.NextBool()) ? 5f : -5f;
        CircleFirst = overrides.CircleFirst ?? rng.NextBool();
        Sideways = overrides.Sideways ?? rng.NextBool();
        StackTargets = [NorthPair[rng.Next(2)], SouthPair[rng.Next(2)]];
        DiagnosticLog.Info($"[KetudukeStrewnBubbles] Roll: northFirst={NorthFirstCentreColumn} circleFirst={CircleFirst} sideways={Sideways} stack={string.Join(",", StackTargets)}");
    }

    // A quarter turn counter-clockwise takes the north-south layout to the east-west one.
    public Vector2 Orient(Vector2 northSouth) => Sideways ? new Vector2(northSouth.Y, -northSouth.X) : northSouth;
    private float OrientFacing(float facing) => Sideways ? facing + MathF.PI / 2f : facing;

    public IReadOnlyList<BubbleLine> Wave(int wave)
    {
        var northColumns = new[] { NorthFirstCentreColumn, -3f * NorthFirstCentreColumn };
        var southColumns = northColumns.Select(x => -x).ToArray();
        if (wave == 1) (northColumns, southColumns) = (southColumns, northColumns);
        return
        [
            .. northColumns.Select(x => new BubbleLine(Orient(new(x, -20f)), OrientFacing(0f))),
            .. southColumns.Select(x => new BubbleLine(Orient(new(x, 20f)), OrientFacing(MathF.PI))),
        ];
    }
}

// Null leaves a roll random.
public sealed class KetudukeStrewnBubblesStateOverrides
{
    public bool? NorthFirstEast { get; set; }
    public bool? CircleFirst { get; set; }
    public bool? Sideways { get; set; }
}
