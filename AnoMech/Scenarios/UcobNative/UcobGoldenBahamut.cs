using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.UcobNative;

public static class UcobGoldenBahamutSpawn
{
    public static readonly Placement Centre = new(Vector3.Zero, 0f);

    public static SimEnemy? Golden(SimWorld world, bool golden = true) => UcobNativeSpawn.GoldenBahamut(world, Centre, golden);
}

// Golden Bahamut's party moves as one huddle.
public static class UcobGoldenBahamutGroup
{
    public static readonly Vector2 UnderTheBoss = new(0f, 3f);
    private const float Huddle = 0.8f;
    public const float Radius = 1f;
    private const float DecideEvery = 0.5f;
    private const float SnapshotAfter = 0.6f;

    public static Vector2 Offset(PartyRole role) => UcobNativeSpawn.Polar2(45f * (int)role, Huddle);

    public static IAiMove At(Vector2 centre) => AiMove.ByRole(PerRole.All.Select(r => (r, centre + Offset(r))).ToArray());

    public static IAiMove Nobody() => AiMove.Create(new Vector2?[8]).NaturalOrder();

    // Where the bots stand, on average; the player's seat may be anywhere.
    public static Vector3 Centre(SimWorld world)
    {
        var bots = Enumerable.Range(0, 8).Select(world.Party.Get).OfType<SimCharacter>()
            .Where(m => m.IsAlive() && world.Party.IsBotDriven(m)).Select(m => m.Position).ToList();
        if (bots.Count == 0) return Vector3.Zero;
        var sum = bots.Aggregate(Vector3.Zero, (a, b) => a + b) / bots.Count;
        return sum with { Y = 0f };
    }

    public static void DodgeTogether(SimWorld world, AiManager ai, UcobExaflareSet set)
    {
        var dodge = new UcobExaflareDodge(set.Hits, Radius);
        var until = set.LastHitAt + SnapshotAfter;
        for (var at = set.FirstTelegraphAt; at <= until; at += DecideEvery)
        {
            var now = at;
            ai.Move(now, () => dodge.Decide(now, Centre(world)) is { } to ? At(new Vector2(to.X, to.Z)) : Nobody(),
                jitter: 0f, deadline: MathF.Min(now + DecideEvery, until), order: "DodgeTheExaflaresTogether");
        }
    }
}
