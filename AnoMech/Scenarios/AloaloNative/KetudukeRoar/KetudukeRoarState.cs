using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeRoar;

public sealed class KetudukeRoarState
{
    // Clockwise from north.
    public static readonly Vector2[] Zaratans = [new(0f, -10f), new(10f, 0f), new(0f, 10f), new(-10f, 0f)];
    public static readonly PartyRole[] Priority = [MainTank, MeleeDpsA, PhysRangedDps, RegenHealer];

    // Retail layouts at Roar: two crystals firing along the ±5 rows, two along the outer or inner
    // columns. The crystals do not move here. UNVERIFIED: mirrored layouts.
    private static readonly SpringCrystal[][] Layouts =
    [
        [new(new(-15f, -5f), true), new(new(-15f, 15f), false), new(new(15f, -15f), false), new(new(15f, 5f), true)],
        [new(new(-15f, -5f), true), new(new(-5f, 15f), false), new(new(5f, -15f), false), new(new(15f, 5f), true)],
    ];

    public IReadOnlyList<SpringCrystal> Crystals { get; }
    // Indices into Zaratans; retail bubbled two neighbours. UNVERIFIED: opposite pairs.
    public IReadOnlyList<int> BubbledZaratans { get; }
    public IReadOnlyList<PartyRole> Bubbles { get; }
    public IReadOnlyList<PartyRole> Fetters { get; }

    public IReadOnlyList<Vector2> SafeTiles => [.. KetudukeArena.Tiles.Where(t => !Crystals.Any(c => KetudukeArena.InLine(t, c)))];

    public KetudukeRoarState(Rng rng, KetudukeRoarStateOverrides overrides)
    {
        Crystals = Layouts[overrides.Layout ?? rng.Next(Layouts.Length)];
        var first = overrides.FirstBubbledZaratan ?? rng.Next(4);
        BubbledZaratans = [first, (first + 1) % 4];
        Bubbles = [KetudukeFlukeGaleState.NorthPair[rng.Next(2)], KetudukeFlukeGaleState.SouthPair[rng.Next(2)]];
        Fetters = [.. Priority.Where(r => !Bubbles.Contains(r))];
        DiagnosticLog.Info($"[KetudukeRoar] Roll: layout={string.Join(",", Crystals.Select(c => $"({c.Tile.X},{c.Tile.Y})"))} "
                           + $"bubbledZaratans={string.Join(",", BubbledZaratans)} bubbles={string.Join(",", Bubbles)}");
    }

    // game8: each debuff's players take its zaratans clockwise from north in T, D1, D2, H priority;
    // floating players take the plain zaratans, bound players the bubbled ones.
    public int ZaratanOf(PartyRole role)
    {
        var floating = Bubbles.Contains(role);
        var players = Priority.Where(r => Bubbles.Contains(r) == floating).ToList();
        var zaratans = Enumerable.Range(0, 4).Where(i => BubbledZaratans.Contains(i) != floating).ToList();
        return zaratans[players.IndexOf(role)];
    }
}

// Null leaves a roll random.
public sealed class KetudukeRoarStateOverrides
{
    public int? Layout { get; set; }
    public int? FirstBubbledZaratan { get; set; }
}
