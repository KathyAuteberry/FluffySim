using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

// Ifrit's two recurring baits. Offsets are from Inferno Howl's and Ifrit's Eruption's cast start.
public sealed class UwuIfritMechanics(SimWorld world)
{
    public const float SearingWindLands = 2.89f;
    public const float FirstPulse = SearingWindLands + 5.07f;
    public const float PulseEvery = 6.0f;
    public static readonly float[] EruptionSets = [0f, 1.96f, 3.96f, 5.99f];
    public const float EruptionResolves = 3.0f;

    // Searing Wind: a 14y burst around its holder every 6s for as long as it lasts.
    public void SearingWind(SimEnemy? ifrit, SimEnemy? helper, PartyRole healer, float duration)
    {
        var holder = world.Party.Get(healer);
        ifrit?.Cast(Actions.InfernoHowlNative, holder);
        world.Events.Add(SearingWindLands, () => holder?.AddStatus(StatusId.SearingWind, duration));
        for (var t = FirstPulse; t < SearingWindLands + duration; t += PulseEvery)
            world.Events.Add(t, () =>
            {
                if (holder == null || !holder.IsAlive()) return;
                helper?.SetPosition(holder.Position);
                helper?.Cast(Actions.SearingWindNative);
            });
    }

    // Four sets of Eruptions under the two players furthest from Ifrit, Searing Wind holders aside.
    public void Eruptions(SimEnemy? ifrit, SimEnemy?[] helpers, Action<Vector3>? landed = null)
    {
        ifrit?.Cast(UwuConstants.ActionId.EruptionIfrit, animationLock: 2.4f);
        for (var set = 0; set < EruptionSets.Length; set++)
        {
            var pair = set;
            world.Events.Add(EruptionSets[set], () =>
            {
                if (ifrit == null) return;
                var baiters = world.Party.ActiveMembers()
                    .Where(m => m.IsAlive() && !m.HasStatus(StatusId.SearingWind))
                    .OrderByDescending(m => Vector3.DistanceSquared(m.Position, ifrit.Position))
                    .Take(2).ToArray();
                for (var i = 0; i < baiters.Length; i++)
                {
                    var at = baiters[i].Position;
                    helpers[(pair * 2 + i) % helpers.Length]?.Cast(Actions.EruptionPuddle, at);
                    if (landed != null) world.Events.Add(EruptionResolves, () => landed(at));
                }
            });
        }
    }
}
