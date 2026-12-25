using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.WakingTitan;

namespace AnoMech.Scenarios.UwuNative.WokenTitan;

// Fight time 0 is 63.0s after Titan's landing Geocrush, after the Tumults; the off tank holds Titan,
// who stands in the sludge of the first gaols with two charges and wakes during the first Weights.
public sealed class UwuWokenTitanScenario : IScenario
{
    public static readonly float[] WeightOfTheLandAt = [4.84f, 7.86f];
    public const int ChargesFromTheTumults = 2;
    // The gaol nearest Titan bursts last.
    private static readonly float[] SludgeAge = [8.0f, 8.75f, 9.5f];
    public const float FirstLandslideAt = 10.72f;
    public const float JumpAt = 21.68f;
    public const float JumpLandsAt = 24.67f;
    public const float RockThrowAt = 27.11f;
    public const float GaolAt = 33.40f;
    // When the party breaks the gaol depends on its damage: here as the Landslide cast starts, so
    // the freed healer still clears it.
    public const float GaolBrokenAt = 39.4f;
    public const float SecondLandslideAt = 39.37f;
    public const float TumultAt = 46.72f;
    public const float RockBusterAt = 54.43f;
    public const float MountainBusterAt = 58.52f;
    // UNVERIFIED: BossMod's guess for the arena after the second jump.
    public const float SecondShrunkArenaRadius = 12f;

    public string Name => "Woken Titan";
    public IPhase Phase => UwuNativeZone.Titan;
    public float BgmSecondsAtStart => 52f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuWokenTitanAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuWokenTitanState? LastState { get; private set; }

    private readonly UwuWokenTitanSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuWokenTitanState state = null!;
    private SimEnemy? titan;
    private UwuGaolSludge? sludge;
    private SimEnemy? gaol;
    private SimEnemy?[] helpers = [];

    public static Vector3 Landing(int cardinal) => UwuSpawn.Polar(cardinal, UwuTitanFrame.LandingRadius);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuWokenTitanState(world.Rng, settings.Overrides);
        var spot = state.Frame.Titan;
        titan = UwuSpawn.Titan(world, new Placement(spot, UwuSpawn.FacingCentre(spot)), charges: ChargesFromTheTumults);
        sludge = new UwuGaolSludge(world, new UwuNativeUtils(world), titan) { SparesPartyFor = 3f };
        for (var i = 0; i < 3; i++)
        {
            var gaolAt = UwuWakingTitanScenario.GaolSlot(i);
            sludge.Add(state.Frame.World(gaolAt.X, gaolAt.Y), SludgeAge[i]);
        }
        helpers = UwuSpawn.Helpers(world, 9);
        gaol = null;
        UwuArena.ShrinkArenaTo16(world);
        world.EnforceArenaBoundary(UwuWakingTitanScenario.ShrunkArenaRadius, "Stood outside the shrunken arena");
        var tank = world.Party.Get(PartyRole.OffTank);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuWokenTitanState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.72f, () => titan?.Follow(tank, Geometry.BossFollowSpeed, Geometry.BossFollowReach));
        world.Events.Add(WeightOfTheLandAt[0], () => titan?.StopMoving());
        WeightOfTheLand(WeightOfTheLandAt[0], state.FirstWeights, 5);
        WeightOfTheLand(WeightOfTheLandAt[1], state.SecondWeights, 7);
        world.Events.Add(FirstLandslideAt, () => UwuTitanLandslides.Cast(world, titan, tank, helpers, woken: Woken));
        world.Events.Add(JumpAt - 2.24f, () =>
        {
            titan?.SetTargetable(false);
            titan?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(JumpAt, () =>
        {
            UwuArena.ShrinkArenaTo12(world);
            titan?.SetPosition(new Placement(Landing(state.Jump), UwuSpawn.FacingCentre(Landing(state.Jump))));
            titan?.Cast(Actions.Geocrush, Landing(state.Jump));
        });
        world.Events.Add(JumpLandsAt - 0.4f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(JumpLandsAt + 0.5f, () => world.EnforceArenaBoundary(SecondShrunkArenaRadius, "Stood outside the shrunken arena"));
        world.Events.Add(JumpAt + 5.36f, () => titan?.SetTargetable(true));
        world.Events.Add(RockThrowAt, () => titan?.Cast(Actions.RockThrow, world.Party.Get(state.GaolHealer)));
        world.Events.Add(28.0f, () => titan?.MoveTo(Vector3.Zero));
        world.Events.Add(GaolAt, Gaol);
        world.Events.Add(GaolAt + 0.80f, () => gaol?.Cast(Actions.GraniteImpact));
        world.Events.Add(SecondLandslideAt, () => UwuTitanLandslides.Cast(world, titan, tank, helpers, woken: Woken));
        world.Events.Add(GaolBrokenAt, BreakGaol);
        for (var k = 0; k < 8; k++) world.Events.Add(TumultAt + 1.1f * k, () => titan?.Cast(Actions.Tumult));
        world.Events.Add(RockBusterAt, () => titan?.Cast(Actions.RockBuster, tank));
        world.Events.Add(MountainBusterAt, () => titan?.Cast(Actions.MountainBuster, tank));
    }

    public void Tick(float delta, float elapsed) => sludge?.Advance(delta);

    private bool Woken => titan?.HasStatus(StatusId.Woken) == true;

    private void WeightOfTheLand(float at, IReadOnlyList<PartyRole> targets, int firstHelper) => world.Events.Add(at, () =>
    {
        titan?.Cast(Actions.WeightOfTheLandTitan);
        for (var i = 0; i < targets.Count; i++)
            if (world.Party.Get(targets[i]) is { } member && member.IsAlive())
                helpers[firstHelper + i]?.Cast(Actions.WeightOfTheLandNative, member.Position);
    });

    private void Gaol()
    {
        if (world.Party.Get(state.GaolHealer) is not { } healer || !healer.IsAlive()) return;
        healer.SetTargetable(false);
        healer.AddStatus(StatusId.Fetters, statusParam: 0);
        healer.StopMoving();
        var spawned = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.GraniteGaol, NameId: BNpcNameId.GraniteGaol,
            LayoutId: BNpcLayoutId.GraniteGaol, Level: 70, Targetable: true, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.HiddenUntilPopIn, Engaged: false, Placement: new Placement(healer.Position, 0)));
        gaol = spawned;
        world.Events.Add(0.68f, () => spawned?.ActorControl.PopIn());
    }

    private void BreakGaol()
    {
        gaol?.CancelCast(CastCancelReason.Cancelled);
        gaol?.Defeat();
        if (world.Party.Get(state.GaolHealer) is not { } healer) return;
        healer.RemoveStatus(StatusId.Fetters);
        healer.SetTargetable(true);
    }
}
