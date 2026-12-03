using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative;

// The black orbs of Generate: each waits where it appeared, then drifts after its player and goes
// off on the first player it touches. Only a Neurolink keeps that from killing the party.
public sealed class UcobHatches(SimWorld world, UcobHazards hazards)
{
    private const float WaitsFor = 4.3f;
    private const float Speed = 4.9f;
    private const float TouchesTargetAt = 2.5f;
    private const float TouchesOthersAt = 1.5f;

    private sealed record Orb(SimEnemy Enemy, SimCharacter Target, float MovesAt);

    private readonly List<Orb> orbs = [];

    public void Spawn(SimEnemy? from, SimCharacter target)
    {
        if (from is null || UcobNativeSpawn.Oviform(world, from.Placement()) is not { } orb) return;
        target.AttachLockonVfx(LockonId.Generate);
        orbs.Add(new Orb(orb, target, world.Events.Elapsed + WaitsFor));
        world.Events.Add(WaitsFor, () =>
        {
            if (target.IsAlive()) orb.HomeIn(target, Speed);
        });
    }

    public void Tick()
    {
        foreach (var orb in orbs.Where(o => world.Events.Elapsed >= o.MovesAt).ToList())
        {
            var touched = Touches(orb, orb.Target, TouchesTargetAt) ? orb.Target
                : world.Party.ActiveMembers().FirstOrDefault(m => Touches(orb, m, TouchesOthersAt));
            if (touched is not null) GoOff(orb, touched);
        }
    }

    private static bool Touches(Orb orb, SimCharacter member, float distance)
        => member.IsAlive() && UcobHazards.Flat(orb.Enemy.Position, member.Position) <= distance;

    private void GoOff(Orb orb, SimCharacter taker)
    {
        orbs.Remove(orb);
        var contained = hazards.InNeurolink(taker) && !taker.HasStatus(StatusId.ManaHypersensitivity);
        DiagnosticLog.Info($"[UcobHatches] {(taker as ISimPartyMember)?.Role} takes an orb, contained: {contained}.");
        if (contained)
        {
            orb.Enemy.Cast(Actions.Hatch(taker), taker);
            taker.RemoveStatus(StatusId.Neurolink);
        }
        else orb.Enemy.Cast(Actions.DeepHatch);
        world.Events.Add(1f, () => orb.Enemy.Despawn());
    }
}
