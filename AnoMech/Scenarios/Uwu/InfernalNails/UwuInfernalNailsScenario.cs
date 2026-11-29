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

namespace AnoMech.Scenarios.Uwu.InfernalNails;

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
    private const float NailHitRange = 8f + 1f;
    // Only a nail with both Eruption stacks charges Ifrit when it bursts.
    private const float SurgeChargesIfritAfter = 1.2f;

    public string Name => "Infernal Nails";
    public IPhase Phase => UwuNativeZone.Ifrit;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuInfernalNailsAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuInfernalNailsState? LastState { get; private set; }

    private readonly UwuInfernalNailsSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuInfernalNailsState state = null!;
    private UwuIfritMechanics mechanics = null!;
    private UwuUtils utils = null!;
    private SimEnemy? ifrit;
    private readonly SimEnemy?[] nails = new SimEnemy?[4];
    private readonly int[] nailStacks = new int[4];
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuInfernalNailsState(world.Rng, settings.Overrides);
        mechanics = new UwuIfritMechanics(world);
        utils = new UwuUtils(world);
        ifrit = UwuSpawn.Ifrit(world, new Placement(Vector3.Zero, 0));
        helpers = UwuSpawn.Helpers(world, 10);
        System.Array.Clear(nails);
        System.Array.Clear(nailStacks);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuInfernalNailsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(HellfireAt, () =>
        {
            ifrit?.Follow(world.Party.Get(PartyRole.OffTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
            ifrit?.Cast(Actions.Hellfire);
        });
        world.Events.Add(VulcanBurstAt, () => ifrit?.Cast(Actions.VulcanBurst));
        foreach (var at in IncinerateAt)
            world.Events.Add(at, () => ifrit?.Cast(Actions.Incinerate, world.Party.Get(PartyRole.OffTank)));
        world.Events.Add(25.0f, () =>
        {
            ifrit?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
            ifrit?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
        });
        world.Events.Add(33.0f, () => ifrit?.Face(world.Party.Get(PartyRole.MainTank)));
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
    }

    public static Vector3 NailSpot(int bearing) => UwuSpawn.Polar(bearing, UwuNails.Radius(bearing));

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
            nail.AddStatus(StatusId.DamageUp, stacks: nailStacks[i], overrideStacks: true);
            nail.AddStatus(StatusId.VulnerabilityDown, stacks: nailStacks[i], overrideStacks: true);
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
                if (utils.Charge(ifrit)) ifrit?.AddStatusParam(StatusId.Woken, 0);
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

    public int NailStacks(int index) => nailStacks[index];
}
