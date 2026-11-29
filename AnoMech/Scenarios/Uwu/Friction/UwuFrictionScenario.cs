using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.Friction;

// Fight time 0 is 37.0s after the pull, as the Spiny Plume is destroyed.
public sealed class UwuFrictionScenario : IScenario
{
    public static readonly Vector3 SpinyPlume = new(-10, 0, 0);
    public const float GigastormAt = 0.62f;
    public const float ShieldAt = 6.02f;
    public static readonly float[] FrictionAt = [11.48f, 17.60f];
    public const float FrictionCastTime = 1.97f;
    public const float FeatherRainAt = 33.24f;

    public string Name => "Friction";
    public IPhase Phase => UwuNativeZone.Garuda;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuFrictionAi()];
    public UwuFrictionState? LastState { get; private set; }

    private SimWorld world = null!;
    private UwuFrictionState state = null!;
    private UwuUtils utils = null!;
    private UwuThermalLow thermalLow = null!;
    private SimEnemy? garuda;
    private SimEnemy? spinyPlume;
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuFrictionState(world.Rng);
        utils = new UwuUtils(world);
        garuda = UwuSpawn.Garuda(world, new Placement(Vector3.Zero, -float.Pi / 2));
        spinyPlume = UwuSpawn.Add(world, BNpcBaseId.SpinyPlume, BNpcNameId.SpinyPlume, BNpcLayoutId.SpinyPlume, new Placement(SpinyPlume, float.Pi / 2));
        helpers = UwuSpawn.Helpers(world, 8);
        thermalLow = new UwuThermalLow(world, helpers[5..8]);
        thermalLow.SetStacks(world.Party.Get(PartyRole.OffTank)!, 2);

        thermalLow.Cleansed += (_, stacks) =>
        {
            if (stacks >= 2) utils.Charge(garuda);
        };

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuFrictionState>)AiStrats[idx]).Run(state, world);

        garuda?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
        world.Events.Add(GigastormAt, () => spinyPlume?.Cast(Actions.Gigastorm));
        world.Events.Add(1.11f, () => garuda?.Cast(Actions.MistralShriek));
        world.Events.Add(3.70f, () => spinyPlume?.Defeat());
        world.Events.Add(ShieldAt, () => thermalLow.RaiseShield(SpinyPlume));
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            world.Events.Add(FrictionAt[i], () => Friction(state.FrictionTargets[index]));
        }
        world.Events.Add(31.72f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        utils.FeatherRain([() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]], FeatherRainAt, FeatherRainAt);
        world.Events.Add(33.87f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(36.02f, () => garuda?.Cast(Actions.AerialBlast));
        world.Events.Add(39.5f, () =>
        {
            thermalLow.Despawn();
            KillWhoeverEndsWithTheWrongThermalLow();
        });
    }

    // Waking Garuda needs these stacks: the ST's Mesohigh cleanse gives Garuda her fourth charge.
    private void KillWhoeverEndsWithTheWrongThermalLow()
    {
        foreach (var (role, expected) in UwuFrictionState.ThermalLowAfterFriction)
            if (world.Party.Get(role) is { } member && member.IsAlive() && UwuThermalLow.Stacks(member) is var stacks && stacks != expected)
                member.Die(SimCharacterDeathExtensions.Environment, $"Ended Friction with {stacks} Thermal Low, not {expected}");
    }

    public void Tick(float delta, float elapsed) => thermalLow?.Tick();

    private void Friction(PartyRole target)
    {
        var cast = garuda?.Cast(Actions.Friction, world.Party.Get(target));
        world.Events.Add(FrictionCastTime + 0.1f, () =>
        {
            if (cast == null) return;
            foreach (var hit in cast.Hits.Where(h => h.Who.IsAlive()))
                thermalLow.AddStack(hit.Who);
        });
    }
}
