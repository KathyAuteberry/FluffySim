using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Scenarios.DmuNative;

// P5's role-targeted autos after Ultima Repeater and Maddening Orchestra: Kefka's tell, then one
// stack each on a tank, a healer and a DPS, 0.81s later.
public static class DmuFellForces
{
    public const float TellToHit = 0.81f;
    public const float VolleyInterval = 3.13f;

    public readonly record struct Targets(PartyRole Tank, PartyRole Healer, PartyRole Dps);

    public static Targets Roll(Rng rng) => new(
        rng.NextObj(PartyRole.MainTank, PartyRole.OffTank),
        rng.NextObj(PartyRole.RegenHealer, PartyRole.ShieldHealer),
        rng.NextDpsRole());

    public static IReadOnlyList<Targets> Roll(Rng rng, int volleys)
    {
        var all = new Targets[volleys];
        for (var i = 0; i < volleys; i++) all[i] = Roll(rng);
        return all;
    }

    public static SimEnemy? SpawnHelper(SimWorld world) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: UmadConstants.BNpcBaseId.KefkaHelper, NameId: UmadConstants.BNpcNameId.Kefka, Level: 1,
        Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(Vector3.Zero, 0f)));

    // Three helpers, one per stack, so the hits land together.
    public static void Schedule(SimWorld world, SimEnemy? kefka, IReadOnlyList<SimEnemy?> helpers, float firstTellAt, IReadOnlyList<Targets> volleys)
    {
        for (var i = 0; i < volleys.Count; i++)
        {
            var tell = firstTellAt + i * VolleyInterval;
            var targets = volleys[i];
            world.Events.Add(tell, () => kefka?.Cast(DmuP5Actions.FellForcesTell));
            world.Events.Add(tell + TellToHit, () =>
            {
                helpers[0]?.Cast(DmuP5Actions.FellForcesTank, world.Party.Get(targets.Tank));
                helpers[1]?.Cast(DmuP5Actions.FellForcesHealer, world.Party.Get(targets.Healer));
                helpers[2]?.Cast(DmuP5Actions.FellForcesDps, world.Party.Get(targets.Dps));
            });
        }
    }

    // Where the retail party and Yan Flash's figure stand: tanks north, healers south-west, DPS
    // south-east, 5-6y out.
    public static Vector2 RoleStack(PartyRole role, int slot) => role switch
    {
        _ when role.IsTank() => new Vector2(slot == 0 ? -0.5f : 0.5f, -5.5f),
        _ when role.IsHealer() => new Vector2(-5f + (slot == 2 ? -0.4f : 0.4f), 5f),
        _ => new Vector2(5.5f + ((slot - 4) % 2 == 0 ? -0.5f : 0.5f), 5.5f + ((slot - 4) / 2 == 0 ? -0.5f : 0.5f)),
    };
}
