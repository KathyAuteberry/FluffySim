using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.Trine;

namespace AnoMech.Postmortem.Checks.Dmu;

// Where each role waits for the wing busters. The old version sends the tanks to the northernmost triangle
// of the first set and everyone else to the southernmost; the simulator only has the new one.
public static class TrineSpots
{
    // How far from the middle of the party's triangle, or from a tank's spot, still counts as being there.
    private const float PartySpread = 5f;
    private const float TankSpread = 4f;
    private const float OffTankRadius = 18.5f;
    private const float MainTankRadius = 9f;
    // One or two people out of place must not pass for the other version.
    private const int ClearLead = 2;

    public static float Spread(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank ? TankSpread : PartySpread;

    // Null when the triangles couldn't be read, or when nothing says which version the party plays.
    public static Func<PartyRole, Vector2>? Of(PullContext ctx, TrineWaves trine, double t)
    {
        if (!ctx.Mana && ctx.Trine == null) return null;
        if (trine.Waves is not [{ Triangles.Count: 3 }, _, { Triangles.Count: 3 }] waves || !waves[2].Triangles.Any(x => x.Centre == Vector2.Zero)) return null;
        var (first, third) = (waves[0].Triangles, waves[2].Triangles);
        var (now, old) = (New(first, third), Old(first, third));
        return (ctx.Trine ?? Shown(ctx.Pull, now, old, t)) switch { TrineVersion.New => now, TrineVersion.Old => old, _ => null };
    }

    private static TrineVersion? Shown(Pull pull, Func<PartyRole, Vector2> now, Func<PartyRole, Vector2> old, double t)
    {
        int There(Func<PartyRole, Vector2> spots) => pull.Party.Count(m => m.Role is { } role && !pull.IsDead(m.Id, t)
            && pull.At(m.Id, t) is { } at && Vector2.Distance(at.At, spots(role)) <= Spread(role));
        var lead = There(now) - There(old);
        // With the party in the same triangle either way, only the main tank's spot can differ.
        if (now(PartyRole.RegenHealer) == old(PartyRole.RegenHealer)) return lead < 0 ? TrineVersion.Old : TrineVersion.New;
        return lead >= ClearLead ? TrineVersion.New : -lead >= ClearLead ? TrineVersion.Old : null;
    }

    private static Func<PartyRole, Vector2> New(IReadOnlyList<TrineTriangle> first, IReadOnlyList<TrineTriangle> third) => role => role switch
    {
        PartyRole.MainTank => DmuTrineAi.MainTankBusterSpot(first, third),
        PartyRole.OffTank => DmuTrineAi.OffTankSpot(first),
        _ => DmuTrineAi.PartyTriangle(first).Centre,
    };

    private static Func<PartyRole, Vector2> Old(IReadOnlyList<TrineTriangle> first, IReadOnlyList<TrineTriangle> third)
    {
        var tanks = first.MinBy(x => x.Centre.Y)!.Centre;
        var party = first.MaxBy(x => x.Centre.Y)!.Centre;
        // Between two corners of the centre triangle, on the side the tanks go to.
        var corners = third.Single(x => x.Centre == Vector2.Zero).Corners;
        var side = Enumerable.Range(0, corners.Count).Select(i => Vector2.Normalize(corners[i] + corners[(i + 1) % corners.Count])).MaxBy(d => Vector2.Dot(d, tanks));
        return role => role switch
        {
            PartyRole.MainTank => side * MainTankRadius,
            PartyRole.OffTank => Vector2.Normalize(tanks) * OffTankRadius,
            _ => party,
        };
    }
}
