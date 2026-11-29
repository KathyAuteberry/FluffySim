using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.WakingGaruda;

// Fight time 0 is 107.0s after the pull, after the sisters' Feather Rains.
public sealed class UwuWakingGarudaScenario : IScenario
{
    public static readonly Vector3 ChiradaSpot = new(15, 0, 0);
    public static readonly Vector3 SuparnaSpot = new(-15, 0, 0);
    public static readonly Vector3 GarudaFirst = new(0, 0, -3.3f);
    public static readonly Vector3 GarudaSecond = new(-5.93f, 0, -3.33f);
    public static readonly Vector3 GarudaLast = new(-6.26f, 0, -4.37f);
    public const float FirstSlipstreamAt = 11.59f;
    public const float TethersAt = 12.39f;
    public const float EyeOfTheStormHitAt = 15.44f;
    public const float MesohighAt = 17.44f;
    public const float DownburstAt = 17.58f;
    public const float FeatherRainAt = 21.06f;
    public const float SecondSlipstreamAt = 32.06f;
    public const float WickedWheelAt = 40.01f;
    public const float WickedWheelHitAt = 43.01f;
    public const float WickedTornadoAt = 45.11f;

    public string Name => "Waking Garuda";
    public IPhase Phase => UwuNativeZone.Garuda;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuWakingGarudaAi()];
    public UwuWakingGarudaState? LastState { get; private set; }

    private SimWorld world = null!;
    private UwuWakingGarudaState state = null!;
    private UwuUtils utils = null!;
    private UwuThermalLow thermalLow = null!;
    private SimEnemy? garuda;
    private readonly SimEnemy?[] sisters = new SimEnemy?[2];
    private readonly SimTether?[] mesohighs = new SimTether?[2];
    private readonly List<SimEnemy?> satinPlumes = [];
    private SimEnemy?[] helpers = [];
    private bool woken;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuWakingGarudaState(world.Rng);
        utils = new UwuUtils(world);
        garuda = UwuSpawn.Garuda(world, new Placement(Vector3.Zero, float.Pi));
        sisters[0] = UwuSpawn.Sister(world, chirada: true, new Placement(ChiradaSpot, UwuSpawn.FacingCentre(ChiradaSpot)));
        sisters[1] = UwuSpawn.Sister(world, chirada: false, new Placement(SuparnaSpot, UwuSpawn.FacingCentre(SuparnaSpot)));
        helpers = UwuSpawn.Helpers(world, 8);
        thermalLow = new UwuThermalLow(world, helpers[5..7]);
        thermalLow.Cleansed += (_, stacks) => woken |= stacks >= 2;
        satinPlumes.Clear();
        woken = false;
        foreach (var (role, stacks) in UwuWakingGarudaState.ThermalLowAfterFriction)
            if (world.Party.Get(role) is { } member) thermalLow.SetStacks(member, stacks);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuWakingGarudaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(3.61f, SpawnSatinPlumes);
        world.Events.Add(10.29f, () => Sisters(s => s.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(11.0f, () => garuda?.MoveTo(GarudaFirst, finalRotation: float.Pi));
        world.Events.Add(FirstSlipstreamAt, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(TethersAt, () =>
        {
            for (var i = 0; i < 2; i++) mesohighs[i] = world.Tether(sisters[i], End.Passable(), TetherId.Mesohigh);
        });
        world.Events.Add(12.44f, () => helpers[7]?.Cast(Actions.EyeOfTheStorm));
        world.Events.Add(MesohighAt, Mesohigh);
        world.Events.Add(DownburstAt, () => garuda?.Cast(Actions.Downburst, world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(19.00f, () =>
        {
            if (woken) utils.Awaken(garuda, false);
        });
        world.Events.Add(19.54f, () => Sisters(s => s.PlayActionTimeline(ActionTimelineId.WarpStart2)));
        utils.FeatherRain([() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]], FeatherRainAt, FeatherRainAt);
        foreach (var (at, i) in new[] { 21.46f, 21.55f, 22.98f, 24.86f }.Select((t, i) => (t, i)))
            world.Events.Add(at, () => satinPlumes[i]?.Defeat());
        world.Events.Add(31.0f, () => garuda?.MoveTo(GarudaSecond, finalRotation: -2.49f));
        world.Events.Add(SecondSlipstreamAt, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(39.5f, () => garuda?.MoveTo(GarudaLast, finalRotation: -2.27f));
        world.Events.Add(WickedWheelAt, () => garuda?.Cast(Actions.WickedWheelAwaken));
        world.Events.Add(WickedTornadoAt, () =>
        {
            if (!woken || garuda == null) return;
            helpers[7]?.SetPosition(garuda.Position);
            helpers[7]?.Cast(Actions.WickedTornado);
        });
    }

    private void SpawnSatinPlumes()
    {
        foreach (var (spot, target) in state.SatinPlumes.Zip(state.SatinPlumeTargets))
        {
            var plume = UwuSpawn.Add(world, BNpcBaseId.SatinPlume, BNpcNameId.SatinPlume, BNpcLayoutId.SatinPlume,
                new Placement(spot, UwuSpawn.FacingCentre(spot)));
            plume?.Follow(world.Party.Get(target), speed: 1.5f);
            satinPlumes.Add(plume);
        }
    }

    private void Mesohigh()
    {
        for (var i = 0; i < 2; i++)
        {
            if (mesohighs[i] is not { B: { } holder } tether) continue;
            tether.Resolved = true;
            sisters[i]?.Cast(Actions.Mesohigh, holder);
            tether.Despawn();
            world.Events.Add(1.03f, () => thermalLow.Cleanse(holder));
        }
    }

    private void Sisters(System.Action<SimEnemy> action)
    {
        foreach (var sister in sisters)
            if (sister != null) action(sister);
    }
}
