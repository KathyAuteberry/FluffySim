using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;

// A rect spring crystal on a 10 y tile: it fires along its row or its column.
public sealed record SpringCrystal(Vector2 Tile, bool FiresAlongRow)
{
    // The packet facing: west along a row, south along a column.
    public float Facing => FiresAlongRow ? -MathF.PI / 2f : 0f;
}

// One of the four Fluke Gale knockbacks: a 20 y square in front of its caster, pushing 20 y forward.
public sealed record Gale(Vector2 Origin, float Facing)
{
    public const float Length = 20f;
    public const float HalfWidth = 10f;
    public const float Push = 20f;

    // Rounded so a push lands exactly on a tile centre: sin and cos of the right angles leave residue.
    public Vector2 Forward => new(MathF.Round(MathF.Sin(Facing), 4), MathF.Round(MathF.Cos(Facing), 4));

    public bool Contains(Vector2 point)
    {
        var offset = point - Origin;
        var along = Vector2.Dot(offset, Forward);
        var side = MathF.Abs(offset.X * Forward.Y - offset.Y * Forward.X);
        return along is >= 0f and <= Length && side <= HalfWidth;
    }
}

public static class KetudukeArena
{
    public const float TileSize = 10f;
    public static readonly float[] Lanes = [-15f, -5f, 5f, 15f];
    public static IEnumerable<Vector2> Tiles => Lanes.SelectMany(x => Lanes.Select(z => new Vector2(x, z)));

    // Same in all four retail Fluke Gales: the south-east and north-west squares push west and east,
    // then the south-west and north-east squares push north and south.
    public static readonly Gale[] FirstGales = [new(new(20f, 10f), -MathF.PI / 2f), new(new(-20f, -10f), MathF.PI / 2f)];
    public static readonly Gale[] SecondGales = [new(new(-10f, 20f), MathF.PI), new(new(10f, -20f), 0f)];

    // Where something carried by both waves of gales ends up.
    public static Vector2 AfterGales(Vector2 at)
    {
        foreach (var wave in new[] { FirstGales, SecondGales })
            if (wave.FirstOrDefault(g => g.Contains(at)) is { } gale)
                at += gale.Forward * Gale.Push;
        return at;
    }

    public static bool InLine(Vector2 tile, SpringCrystal crystal) => crystal.FiresAlongRow
        ? MathF.Abs(tile.Y - crystal.Tile.Y) < TileSize / 2f
        : MathF.Abs(tile.X - crystal.Tile.X) < TileSize / 2f;
}

public sealed class KetudukeFlukeGaleState
{
    // Retail layouts at the first Bubble Net: one crystal per row, two firing along rows.
    // UNVERIFIED: other layouts may exist; a 180° turn of one plays the same against these gales.
    private static readonly SpringCrystal[][] Layouts =
    [
        [new(new(-15f, -5f), false), new(new(-5f, 5f), true), new(new(5f, -15f), true), new(new(15f, 15f), false)],
        [new(new(-5f, -5f), false), new(new(-5f, 15f), true), new(new(15f, -15f), true), new(new(15f, 5f), false)],
        [new(new(-15f, 15f), false), new(new(-5f, -15f), true), new(new(5f, 5f), true), new(new(15f, -5f), false)],
    ];

    public static readonly PartyRole[] NorthPair = [MainTank, PhysRangedDps];
    public static readonly PartyRole[] SouthPair = [RegenHealer, MeleeDpsA];

    public IReadOnlyList<SpringCrystal> Crystals { get; }
    public bool SpreadFirst { get; }
    public IReadOnlyList<PartyRole> Bubbles { get; }
    public IReadOnlyList<PartyRole> Fetters { get; }
    public IReadOnlyList<PartyRole> StackTargets { get; }

    public IReadOnlyList<SpringCrystal> FinalCrystals => [.. Crystals.Select(c => c with { Tile = KetudukeArena.AfterGales(c.Tile) })];
    public IReadOnlyList<Vector2> SafeTiles => [.. KetudukeArena.Tiles.Where(t => !FinalCrystals.Any(c => KetudukeArena.InLine(t, c)))];

    public KetudukeFlukeGaleState(Rng rng, KetudukeFlukeGaleStateOverrides overrides)
    {
        var layout = Layouts[overrides.Layout ?? rng.Next(Layouts.Length)];
        Crystals = (overrides.TurnLayout ?? rng.NextBool()) ? [.. layout.Select(c => c with { Tile = -c.Tile })] : layout;
        SpreadFirst = overrides.SpreadFirst ?? rng.NextBool();
        var northBubble = overrides.NorthBubble ?? NorthPair[rng.Next(2)];
        var southBubble = overrides.SouthBubble ?? SouthPair[rng.Next(2)];
        Bubbles = [northBubble, southBubble];
        Fetters = [.. NorthPair.Concat(SouthPair).Where(r => !Bubbles.Contains(r))];
        StackTargets = [NorthPair[rng.Next(2)], SouthPair[rng.Next(2)]];
        DiagnosticLog.Info($"[KetudukeFlukeGale] Roll: crystals={string.Join(",", Crystals.Select(c => $"({c.Tile.X},{c.Tile.Y}){(c.FiresAlongRow ? "row" : "col")}"))} "
                           + $"spreadFirst={SpreadFirst} bubbles={string.Join(",", Bubbles)} stack={string.Join(",", StackTargets)}");
    }
}

// Null leaves a roll random.
public sealed class KetudukeFlukeGaleStateOverrides
{
    public int? Layout { get; set; }
    public bool? TurnLayout { get; set; }
    public bool? SpreadFirst { get; set; }
    public PartyRole? NorthBubble { get; set; }
    public PartyRole? SouthBubble { get; set; }
}
