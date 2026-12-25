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
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Friction;

// Fight time 0 is the pull.
public sealed class UwuFrictionScenario : IScenario
{
    public static readonly Vector3 SpinyPlumeSpawn = new(-10, 0, 0);
    public const float MistralSongAt = 10.13f;
    public const float FirstFeatherRainAt = 35.34f;
    public const float GigastormAt = 37.62f;
    public const float ShieldAt = 43.02f;
    public static readonly float[] FrictionAt = [48.48f, 54.60f];
    public const float FrictionCastTime = 1.97f;
    public const float SecondFeatherRainAt = 70.24f;
    public const float AerialBlastAt = 73.02f;
    public const float ThermalLowCheckAt = 76.5f;

    public string Name => "Friction";
    public IPhase Phase => UwuNativeZone.Garuda;
    public bool SupportsMultiplayer => true;
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuFrictionAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuFrictionState? LastState { get; private set; }

    private readonly UwuFrictionSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuFrictionState state = null!;
    private UwuNativeUtils utils = null!;
    private UwuThermalLow thermalLow = null!;
    private SimEnemy? garuda;
    private SimEnemy? spinyPlume;
    private SimEnemy?[] helpers = [];
    private readonly List<SimEnemy?> satinPlumes = [];
    private SimTether? spinyTether;
    private Vector3 tornadoAt;

    public void RunLeadIn(SimWorld worldParam)
    {
        world = worldParam;
        state = LastState = new UwuFrictionState(world.Rng, settings.Overrides);
        utils = new UwuNativeUtils(world);
        garuda = UwuSpawn.Garuda(world, new Placement(Vector3.Zero, float.Pi));
        helpers = UwuSpawn.Helpers(world, 9);
        thermalLow = new UwuThermalLow(world, helpers[6..9]);
        thermalLow.Cleansed += (_, stacks) =>
        {
            if (stacks >= 2) utils.ChargeAfterHit(garuda);
        };
        satinPlumes.Clear();
        spinyPlume = null;
        spinyTether = null;
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuFrictionState>)AiStrats[idx]).Run(state, world);

        garuda?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
        world.Events.Add(4.94f, () => world.Party.Get(state.MistralSongHealer)?.AttachLockonVfx(LockonId.MistralSong));
        world.Events.Add(5.13f, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(MistralSongAt, MistralSong);
        foreach (var at in new[] { 13.26f, 19.42f, 25.59f })
            world.Events.Add(at, () => helpers[5]?.Cast(Actions.GreatWhirlwind, tornadoAt));
        world.Events.Add(15.27f, () => garuda?.PlayActionTimeline(TimelineId.RazorPlume));
        world.Events.Add(18.50f, SpawnPlumes);
        world.Events.Add(20.45f, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(21.39f, TetherSpinyPlumeToNearest);
        world.Events.Add(26.40f, () => garuda?.Cast(Actions.Downburst, world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(26.53f, Cyclone);
        world.Events.Add(33.74f, () => garuda?.SetTargetable(false));
        world.Events.Add(33.82f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        foreach (var (at, i) in new[] { 34.85f, 34.99f, 35.17f, 35.39f }.Select((t, i) => (t, i)))
            world.Events.Add(at, () => satinPlumes[i]?.Defeat());
        utils.FeatherRain(FeatherRainDummies(), 33.82f, FirstFeatherRainAt);
        world.Events.Add(35.66f, Cyclone);
        world.Events.Add(35.90f, () => garuda?.SetPosition(new Placement(Vector3.Zero, float.Pi)));
        world.Events.Add(35.97f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(GigastormAt, () =>
        {
            spinyTether?.Despawn();
            spinyPlume?.Cast(Actions.Gigastorm);
        });
        world.Events.Add(38.02f, () => garuda?.SetTargetable(true));
        world.Events.Add(38.11f, () => garuda?.Cast(Actions.MistralShriek));
        world.Events.Add(40.70f, () => spinyPlume?.Defeat());
        world.Events.Add(ShieldAt, () => thermalLow.RaiseShield(spinyPlume?.Position ?? SpinyPlumeSpawn));
        for (var i = 0; i < 2; i++)
        {
            var index = i;
            world.Events.Add(FrictionAt[i], () => Friction(state.FrictionTargets[index]));
        }
        world.Events.Add(68.64f, () => garuda?.SetTargetable(false));
        world.Events.Add(68.72f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        utils.FeatherRain(FeatherRainDummies(), 68.72f, SecondFeatherRainAt);
        world.Events.Add(70.87f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(72.93f, () => garuda?.SetTargetable(true));
        world.Events.Add(AerialBlastAt, () => garuda?.Cast(Actions.AerialBlast));
        world.Events.Add(ThermalLowCheckAt, () =>
        {
            thermalLow.Despawn();
            KillWhoeverEndsWithTheWrongThermalLow();
        });
    }

    public void Tick(float delta, float elapsed) => thermalLow?.Tick();

    private System.Func<SimEnemy?>[] FeatherRainDummies() => [() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]];

    private void MistralSong()
    {
        var healer = world.Party.Get(state.MistralSongHealer);
        garuda?.Face(healer);
        var cast = garuda?.Cast(Actions.MistralSongGaruda, healer);
        world.Events.Add(1.0f, () =>
        {
            tornadoAt = cast?.Hits is [var first, ..] ? first.At : healer?.Position ?? Vector3.Zero;
            garuda?.Face(world.Party.Get(PartyRole.MainTank));
        });
    }

    private void SpawnPlumes()
    {
        spinyPlume = UwuSpawn.Add(world, BNpcBaseId.SpinyPlume, BNpcNameId.SpinyPlume, BNpcLayoutId.SpinyPlume,
            new Placement(SpinyPlumeSpawn, float.Pi / 2));
        foreach (var (spot, target) in state.SatinPlumes.Zip(state.SatinPlumeTargets))
        {
            var plume = UwuSpawn.Add(world, BNpcBaseId.SatinPlume, BNpcNameId.SatinPlume, BNpcLayoutId.SatinPlume,
                new Placement(spot, UwuSpawn.FacingCentre(spot)));
            plume?.Follow(world.Party.Get(target), speed: 1.5f);
            satinPlumes.Add(plume);
        }
    }

    // The plume tethers to whoever hits it first, which is whoever reached it first.
    private void TetherSpinyPlumeToNearest()
    {
        if (spinyPlume == null) return;
        var nearest = world.Party.ActiveMembers().Where(m => m.IsAlive())
            .OrderBy(m => Vector3.DistanceSquared(m.Position, spinyPlume.Position)).FirstOrDefault();
        spinyTether = world.Tether(spinyPlume, nearest, TetherId.SpinyPlume);
    }

    private void Cyclone()
    {
        if (spinyTether?.B is not { } holder || !holder.IsAlive()) return;
        spinyPlume?.Cast(Actions.Cyclone, holder);
        world.Events.Add(0.5f, () => thermalLow.AddStack(holder));
    }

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

    // Waking Garuda needs these stacks: the ST's Mesohigh cleanse gives Garuda her fourth charge.
    private void KillWhoeverEndsWithTheWrongThermalLow()
    {
        foreach (var (role, expected) in UwuFrictionState.ThermalLowAfterFriction)
            if (world.Party.Get(role) is { } member && member.IsAlive() && UwuThermalLow.Stacks(member) is var stacks && stacks != expected)
                member.Die(SimCharacterDeathExtensions.Environment, $"Ended Friction with {stacks} Thermal Low, not {expected}");
    }
}
