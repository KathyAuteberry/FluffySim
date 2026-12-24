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

namespace AnoMech.Scenarios.UwuNative.InfernalNails;

// Fight time 0 is 3.0s before Ifrit's opening Hellfire.
public sealed class UwuInfernalNailsScenario : IScenario
{
    public const float HellfireAt = 3.0f;
    public const float VulcanBurstAt = 14.16f;
    public static readonly float[] IncinerateAt = [16.98f, 20.10f, 24.20f];
    public const float NailsAt = 30.80f;
    public const float InfernoHowlAt = 36.63f;
    public const float EruptionAt = 41.79f;
    public static readonly float[] NailDiesAt = [54.91f, 59.51f, 62.33f, 63.80f];
    // Ifrit jumps back to the centre before his second Hellfire.
    public const float ReturnsToCentreAt = 61.63f;
    public const float SecondHellfireAt = 66.0f;
    public const float SecondHowlAt = 75.40f;
    public const float SecondEruptionAt = 80.52f;
    public static readonly Vector3[] CloneSpots = [new(0, 0, 19.5f), new(19.5f, 0, 0)];
    public const float FirstCycloneAt = 87.55f;
    public const float FirstCycloneHitAt = 90.55f;
    public const float ThirdHowlAt = 93.48f;
    public const float FlamingCrushMarkerAt = 100.53f;
    public const float FlamingCrushAt = 105.65f;
    public const float CardinalRadius = 19.5f;
    public const float IntercardinalRadius = 13.7f * 1.41421356f;
    public const float IfritsAppearAt = 111.96f;
    public static readonly float[] DashAt = [114.04f, 115.52f, 116.90f, 118.32f];
    public const float DashResolves = 3.0f;
    public const float CrossAt = 119.15f;
    private const float NailHitRange = 8f + 1f;
    // Only a nail with both Eruption stacks charges Ifrit when it bursts.
    private const float SurgeChargesIfritAfter = 1.2f;

    public string Name => "Nails and Crimson Cyclones";
    public IPhase Phase => UwuNativeZone.Ifrit;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuInfernalNailsAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuInfernalNailsState? LastState { get; private set; }

    private readonly UwuInfernalNailsSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuInfernalNailsState state = null!;
    private UwuIfritMechanics mechanics = null!;
    private UwuNativeUtils utils = null!;
    private SimEnemy? ifrit;
    private readonly SimEnemy?[] nails = new SimEnemy?[4];
    private readonly int[] nailStacks = new int[4];
    private readonly SimEnemy?[] clones = new SimEnemy?[2];
    private readonly SimEnemy?[] dashers = new SimEnemy?[4];
    private SimEnemy?[] helpers = [];
    private PartyRole holder = PartyRole.OffTank;
    private bool warped;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuInfernalNailsState(world.Rng, settings.Overrides);
        mechanics = new UwuIfritMechanics(world);
        utils = new UwuNativeUtils(world);
        ifrit = UwuSpawn.Ifrit(world, new Placement(Vector3.Zero, 0));
        helpers = UwuSpawn.Helpers(world, 10);
        System.Array.Clear(nails);
        System.Array.Clear(nailStacks);
        System.Array.Clear(clones);
        System.Array.Clear(dashers);
        holder = PartyRole.OffTank;
        warped = false;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuInfernalNailsState>)AiStrats[idx]).Run(state, world);

        if (ifrit != null) ifrit.Provoked += TakenOverBy;
        world.Events.Add(HellfireAt - 0.1f, () => ifrit?.SetTargetable(true));
        world.Events.Add(HellfireAt, () =>
        {
            FollowTank(PartyRole.OffTank);
            ifrit?.Cast(Actions.Hellfire);
        });
        world.Events.Add(VulcanBurstAt, () => ifrit?.Cast(Actions.VulcanBurst));
        foreach (var at in IncinerateAt)
            world.Events.Add(at, () => ifrit?.Cast(Actions.Incinerate, world.Party.Get(holder)));
        world.Events.Add(IncinerateAt[2] + 0.7f, () =>
        {
            if (holder != PartyRole.MainTank) world.Announce("MT: Provoke Ifrit now.");
        });
        world.Events.Add(NailsAt, KillTheMainTankIfIfritIsStillOnTheOffTank);
        world.Events.Add(27.33f, () => ifrit?.Cast(ActionId.SummonNails, animationLock: 0.6f));
        world.Events.Add(NailsAt, SpawnNails);
        world.Events.Add(36.50f, InfernalFetters);
        world.Events.Add(InfernoHowlAt, () => mechanics.SearingWind(ifrit, helpers[8], state.SearingWindHealer, 18f));
        world.Events.Add(EruptionAt, () => mechanics.Eruptions(ifrit, helpers[..8], StackNailsUnder));
        for (var k = 0; k < 4; k++)
        {
            var order = k;
            world.Events.Add(NailDiesAt[k], () => DestroyNail(state.NailKillOrder[order]));
        }

        world.Events.Add(ReturnsToCentreAt, () =>
        {
            warped = true;
            ifrit?.Follow(null, 0f, 0f);
        });
        utils.JumpTo(ifrit, ReturnsToCentreAt, new Placement(Vector3.Zero, 0));
        world.Events.Add(SecondHellfireAt, () =>
        {
            warped = false;
            FollowTank(holder);
            ifrit?.Cast(Actions.Hellfire);
        });
        world.Events.Add(SecondHowlAt, () => mechanics.SearingWind(ifrit, helpers[8], state.CycloneSearingWindHealer, 30f));
        world.Events.Add(SecondEruptionAt, () => mechanics.Eruptions(ifrit, helpers[..8]));
        world.Events.Add(FirstCycloneAt - 1.2f, SpawnClones);
        world.Events.Add(FirstCycloneAt - 1.0f, () =>
        {
            foreach (var clone in clones) clone?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(FirstCycloneAt, () =>
        {
            foreach (var clone in clones) clone?.Cast(Actions.CrimsonCyclone);
        });
        world.Events.Add(FirstCycloneHitAt + 1.5f, () =>
        {
            foreach (var clone in clones) clone?.Despawn();
        });
        world.Events.Add(ThirdHowlAt, () => mechanics.SearingWind(ifrit, helpers[9], state.LastSearingWindHealer, 30f));
        world.Events.Add(FlamingCrushMarkerAt, () => world.Party.Get(state.FlamingCrushTarget)?.AttachLockonVfx(LockonId.FlamingCrush));
        world.Events.Add(FlamingCrushAt, () => ifrit?.Cast(Actions.FlamingCrush, world.Party.Get(state.FlamingCrushTarget)));

        world.Events.Add(IfritsAppearAt - 2.2f, () =>
        {
            warped = true;
            ifrit?.SetTargetable(false);
            ifrit?.Follow(null, 0f, 0f);
            ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(IfritsAppearAt - 0.1f, PlaceDashers);
        world.Events.Add(IfritsAppearAt, () =>
        {
            foreach (var dasher in dashers) dasher?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        for (var k = 0; k < 4; k++)
        {
            var dash = k;
            world.Events.Add(DashAt[k], () => dashers[dash]?.Cast(Actions.CrimsonCyclone));
        }
        world.Events.Add(CrossAt, Cross);
        world.Events.Add(DashAt[3] + DashResolves + 2.15f, () =>
        {
            ifrit?.SetPosition(new Placement(Vector3.Zero, 0));
            ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            warped = false;
            FollowTank(holder);
            for (var k = 1; k < 4; k++) dashers[k]?.Despawn();
        });
        world.Events.Add(DashAt[3] + 7.17f, () => ifrit?.SetTargetable(true));
    }

    public static Vector3 NailSpot(int bearing) => UwuSpawn.Polar(bearing, UwuNails.Radius(bearing));

    public static Vector3 DashSpot(int bearing) => UwuSpawn.Polar(bearing, bearing % 90 == 0 ? CardinalRadius : IntercardinalRadius);

    public int NailStacks(int index) => nailStacks[index];

    // Provoke moves Ifrit to its user; the tanks' order is all the enmity modelled.
    private void TakenOverBy(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } member || !by.IsAlive()) return;
        DiagnosticLog.Info($"[UwuInfernalNails] {member.Role} Provoked Ifrit at {world.Events.Elapsed:F2}.");
        if (warped) holder = member.Role;
        else FollowTank(member.Role);
    }

    private void KillTheMainTankIfIfritIsStillOnTheOffTank()
    {
        if (holder == PartyRole.MainTank || world.Party.Get(PartyRole.MainTank) is not { } tank || !tank.IsAlive()) return;
        tank.Die(SimCharacterDeathExtensions.Environment, "Didn't Provoke Ifrit after the third Incinerate");
    }

    private void FollowTank(PartyRole role)
    {
        holder = role;
        var tank = world.Party.Get(role);
        ifrit?.SetTarget(tank, follow: false);
        ifrit?.Follow(tank, Geometry.BossFollowSpeed, Geometry.BossFollowReach);
    }

    private void SpawnNails()
    {
        var bearings = UwuNails.Bearings(state.NailRotation);
        for (var i = 0; i < 4; i++)
            nails[i] = UwuSpawn.Add(world, BNpcBaseId.InfernalNail, BNpcNameId.InfernalNail, BNpcLayoutId.InfernalNail,
                new Placement(NailSpot(bearings[i]), 0));
    }

    private void StackNailsUnder(Vector3 eruption)
    {
        for (var i = 0; i < 4; i++)
        {
            if (nails[i] is not { } nail || !nail.IsAlive() || nailStacks[i] >= 2) continue;
            if (Vector3.Distance(nail.Position, eruption) > NailHitRange) continue;
            nailStacks[i]++;
            nail.SetStatusStacks(StatusId.DamageUp, nailStacks[i]);
            nail.SetStatusStacks(StatusId.VulnerabilityDown, nailStacks[i]);
            nail.SetModelScale(nailStacks[i] == 1 ? 1.5f : 2f);
            DiagnosticLog.Info($"[UwuInfernalNails] Nail {i} takes an Eruption: {nailStacks[i]} stack(s).");
        }
    }

    private void DestroyNail(int index)
    {
        if (nails[index] is not { } nail || !nail.IsAlive()) return;
        nail.Cast(Actions.InfernalSurge);
        world.Events.Add(0.3f, () => nail.Defeat());
        if (nailStacks[index] >= 2)
            world.Events.Add(SurgeChargesIfritAfter, () =>
            {
                if (utils.Charge(ifrit)) ifrit?.AddStatus(StatusId.Woken, statusParam: 0);
            });
    }

    private void InfernalFetters()
    {
        var dps = world.Party.Get(state.FettersDps);
        var tank = world.Party.Get(PartyRole.OffTank);
        world.Tether(dps, tank, TetherId.InfernalFetters);
        dps?.AddStatus(StatusId.InfernalFetters);
        tank?.AddStatus(StatusId.InfernalFetters);
    }

    private void SpawnClones()
    {
        for (var i = 0; i < 2; i++) clones[i] = UwuSpawn.IfritClone(world, new Placement(CloneSpots[i], UwuSpawn.FacingCentre(CloneSpots[i])));
    }

    // The real Ifrit takes the first dash; clones take the rest.
    private void PlaceDashers()
    {
        var bearings = state.DashBearings;
        for (var k = 0; k < 4; k++)
        {
            var spot = new Placement(DashSpot(bearings[k]), UwuSpawn.FacingCentre(DashSpot(bearings[k])));
            if (k == 0)
            {
                ifrit?.SetPosition(spot);
                dashers[0] = ifrit;
            }
            else dashers[k] = UwuSpawn.IfritClone(world, spot);
        }
    }

    // The woken Ifrit's afterburn: two lines through the centre at 45° to its dash.
    private void Cross()
    {
        if (ifrit?.HasStatus(StatusId.Woken) != true) return;
        var first = state.DashBearings[0];
        int[] lines = [first + 45, first + 135];
        for (var i = 0; i < 2; i++)
        {
            var spot = UwuSpawn.Polar(lines[i], IntercardinalRadius);
            helpers[i]?.SetPosition(new Placement(spot, UwuSpawn.FacingCentre(spot)));
            helpers[i]?.Cast(Actions.CrimsonCycloneAwaken);
        }
    }
}
