using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative.DragonKing;

namespace AnoMech.Tests;

public class DsrDragonKingStateTests
{
    private const float BotSpread = 0.71f;

    [Test]
    public void TheStaticSouthDodgeClearsEveryExaflarePattern()
    {
        var failures = new List<string>();
        for (var pattern = 0; pattern < 512; pattern++)
        {
            int[] headings = [pattern % 8, pattern / 8 % 8, pattern / 64];
            var state = new DsrDragonKingState(new Rng(0), new DsrDragonKingStateOverrides { ExaflareHeadings = [headings, headings, headings] });
            var south = DsrDragonKingState.Spot(EdgeSpot.Tanks);
            var all = Enum.GetValues<EdgeSpot>().SelectMany(s => state.ExaflareExplosions(0, s).Select(e => (Spot: s, Explosion: e))).ToList();
            bool Clear(Vector2 at, Func<(EdgeSpot Spot, Explosion Explosion), bool> when)
                => all.Where(when).All(e => Vector2.Distance(at, e.Explosion.At) > DsrDragonKingState.ExaflareRadius + BotSpread);
            var second = DsrDragonKingState.ExaflareDelays[1];
            var third = DsrDragonKingState.ExaflareDelays[2];
            var fifth = DsrDragonKingState.ExaflareDelays[4];
            if (!Clear(south, e => e.Explosion.Delay == second && e.Spot != EdgeSpot.Tanks)
                || !Clear(south, e => e.Explosion.Delay == second && e.Spot == EdgeSpot.Tanks)
                || !Clear(DsrDragonKingState.SouthOfTheExaflares, e => e.Explosion.Delay >= third)
                || !Clear(south, e => e.Explosion.Delay >= fifth)
                || !Clear(DsrDragonKingState.ExaflareDarkTankSpot, e => e.Explosion.Delay >= fifth)
                || !Clear(DsrDragonKingState.ExaflareLightTankSpot, e => e.Explosion.Delay >= fifth))
                failures.Add(string.Join(",", headings));
        }
        Assert.That(failures, Is.Empty);
    }

    [Test]
    public void EachMechanicRollsItsOwnAscalon([Range(0, 49)] int seed)
        => Assert.That(new DsrDragonKingState(new Rng(seed)).Elements, Has.Count.EqualTo(8));

    [Test]
    public void ExaflaresPointAlongTheEightDirections([Range(0, 49)] int seed)
    {
        var state = new DsrDragonKingState(new Rng(seed));
        Assert.That(state.ExaflareHeadings, Has.Count.EqualTo(DsrDragonKingState.Cycles));
        Assert.That(state.ExaflareHeadings.SelectMany(h => h).All(h => h is >= 0 and < 8));
    }

    [Test]
    public void GigaflaresBlastEachSpotOnceOppositeIt([Range(0, 49)] int seed)
    {
        var state = new DsrDragonKingState(new Rng(seed));
        for (var cycle = 0; cycle < DsrDragonKingState.GigaflareCycles; cycle++)
        {
            Assert.That(state.GigaflareOrder[cycle].OrderBy(i => i), Is.EqualTo(new[] { 0, 1, 2 }));
            for (var blast = 0; blast < 3; blast++)
            {
                var spot = state.GigaflareSpot(cycle, blast);
                Assert.That(spot.Length(), Is.EqualTo(DsrDragonKingState.GigaflareRadius).Within(0.01f));
                var under = DsrDragonKingState.Spot((EdgeSpot)state.GigaflareOrder[cycle][blast]);
                Assert.That(Vector2.Dot(Vector2.Normalize(spot), Vector2.Normalize(under)), Is.EqualTo(-1f).Within(0.001f));
            }
        }
    }

    internal static DsrDragonKingStateOverrides Pinned() => new()
    {
        ExaflareHeadings = [[4, 7, 2], [5, 3, 3], [5, 4, 3]],
        Elements =
        [
            AscalonElement.Flames, AscalonElement.Flames, AscalonElement.Flames,
            AscalonElement.Ice, AscalonElement.Flames, AscalonElement.Flames,
            AscalonElement.Flames, AscalonElement.Ice,
        ],
        GigaflareOrder = [[1, 0, 2], [0, 1, 2]],
    };
}
