using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative;

public abstract class UcobTrioAi<TState> : IScenarioAi<TState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    protected AiManager Ai { get; private set; } = null!;
    protected SimWorld World { get; private set; } = null!;
    protected TState State { get; private set; } = default!;

    protected abstract void Play();

    public void Run(TState state, SimWorld world)
    {
        State = state;
        World = world;
        Ai = new AiManager(world, BotReaction.Read);
        Play();
    }

    protected void Place(float at, Func<PartyRole, Vector2?> spot, float jitter = 0.2f, float? arrival = null, bool sprint = false, BotReaction? reaction = null)
        => Ai.Move(at, () => AiMove.ByRole(PerRole.All.Select(r => (Role: r, Spot: spot(r))).Where(s => s.Spot is not null)
            .Select(s => (s.Role, s.Spot!.Value)).ToArray()), jitter: jitter, arrivalTime: arrival, sprint: sprint, reaction: reaction);

    protected void PlaceOne(float at, PartyRole role, Func<Vector2> spot, bool sprint = false, BotReaction? reaction = null)
        => Ai.Move(at, () => AiMove.ByRole((role, spot())), jitter: 0f, sprint: sprint, reaction: reaction);

    protected void TanksTakeTheTethers(float from, float until, Func<PartyRole, Vector2> carryTo)
    {
        for (var t = from; t < until - 0.1f; t += 0.3f)
            World.Events.Add(t, () =>
            {
                var tethers = World.Children.OfType<SimTether>().Where(x => x.TetherId == TetherId.TempestWing && x.IsActive).ToList();
                List<SimCharacter> tanks = [];
                foreach (var role in new[] { PartyRole.MainTank, PartyRole.OffTank })
                    if (World.Party.Get(role) is { } tank && tank.IsAlive()) tanks.Add(tank);
                foreach (var tank in tanks.Where(t => tethers.Any(x => ReferenceEquals(x.B, t))).ToList())
                {
                    tethers.RemoveAll(x => ReferenceEquals(x.B, tank));
                    tanks.Remove(tank);
                    if (tank is not ISimPartyMember seat || !World.Party.IsBotDriven(tank)) continue;
                    var spot = carryTo(seat.Role);
                    if (Vector2.Distance(new Vector2(tank.Position.X, tank.Position.Z), spot) > 0.5f) tank.MoveTo(new Vector3(spot.X, 0f, spot.Y), 6.5f);
                }
                foreach (var tether in tethers)
                {
                    if (tether.B is not { } holder || tanks.Count == 0) continue;
                    var tank = tanks.MinBy(t => Vector3.Distance(t.Position, holder.Position))!;
                    tanks.Remove(tank);
                    if (World.Party.IsBotDriven(tank) && !tank.IsIntercepting) tank.Intercept(tether, 1.5f);
                }
            });
    }
}
