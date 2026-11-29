using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.MarioKart;

// Fight time 0 is 80.0s after Titan's landing Geocrush; the off tank holds woken Titan.
public sealed class UwuMarioKartScenario : IScenario
{
    public const float JumpAt = 4.68f;
    public const float JumpLandsAt = 7.67f;
    public const float RockThrowAt = 10.11f;
    public const float GaolAt = 16.40f;
    // UNVERIFIED: when the party breaks the gaol depends on its damage; early enough to clear the
    // Landslides, as the strategy asks.
    public const float GaolBrokenAt = 21.0f;
    public const float LandslideAt = 22.37f;
    public const float TumultAt = 29.72f;
    public const float RockBusterAt = 37.43f;
    public const float MountainBusterAt = 41.52f;
    // UNVERIFIED: BossMod's guess for the arena after the second jump.
    public const float ShrunkArenaRadius = 12f;

    public string Name => "Mario Kart";
    public IPhase Phase => UwuNativeZone.Titan;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuMarioKartAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuMarioKartState? LastState { get; private set; }

    private readonly UwuMarioKartSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuMarioKartState state = null!;
    private SimEnemy? titan;
    private SimEnemy? gaol;
    private SimEnemy?[] helpers = [];

    public static Vector3 Landing(int cardinal) => UwuSpawn.Polar(cardinal, UwuTitanFrame.LandingRadius);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuMarioKartState(world.Rng, settings.Overrides);
        var start = UwuSpawn.Polar(state.Start, 9.5f);
        titan = UwuSpawn.Titan(world, new Placement(start, UwuSpawn.FacingCentre(start)));
        titan?.AddStatusParam(StatusId.Woken, 0);
        helpers = UwuSpawn.Helpers(world, 6);
        gaol = null;
        UwuArena.ShrinkArenaTo16(world);
        world.EnforceArenaBoundary(Uwu.WakingTitan.UwuWakingTitanScenario.ShrunkArenaRadius, "Stood outside the shrunken arena");
        var tank = world.Party.Get(PartyRole.OffTank);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuMarioKartState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(JumpAt - 0.5f, () => titan?.Face(Landing(state.Jump)));
        world.Events.Add(JumpAt, () =>
        {
            UwuArena.ShrinkArenaTo12(world);
            titan?.Cast(Actions.Geocrush, Landing(state.Jump));
            titan?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(JumpLandsAt - 0.4f, () =>
        {
            titan?.SetPosition(new Placement(Landing(state.Jump), UwuSpawn.FacingCentre(Landing(state.Jump))));
            titan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(JumpLandsAt + 0.5f, () => world.EnforceArenaBoundary(ShrunkArenaRadius, "Stood outside the shrunken arena"));
        world.Events.Add(RockThrowAt, () => titan?.Cast(Actions.RockThrow, world.Party.Get(state.GaolHealer)));
        world.Events.Add(11.0f, () => titan?.MoveTo(Vector3.Zero));
        world.Events.Add(GaolAt, Gaol);
        world.Events.Add(GaolAt + 0.80f, () => gaol?.Cast(Actions.GraniteImpact));
        world.Events.Add(GaolBrokenAt, BreakGaol);
        world.Events.Add(LandslideAt, () => UwuTitanLandslides.Cast(world, titan, tank, helpers, woken: true));
        for (var k = 0; k < 8; k++) world.Events.Add(TumultAt + 1.1f * k, () => titan?.Cast(Actions.Tumult));
        world.Events.Add(RockBusterAt, () => titan?.Cast(Actions.RockBuster, tank));
        world.Events.Add(MountainBusterAt, () => titan?.Cast(Actions.MountainBuster, tank));
    }

    private void Gaol()
    {
        if (world.Party.Get(state.GaolHealer) is not { } healer || !healer.IsAlive()) return;
        healer.SetTargetable(false);
        healer.AddStatusParam(StatusId.Fetters, 0);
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
