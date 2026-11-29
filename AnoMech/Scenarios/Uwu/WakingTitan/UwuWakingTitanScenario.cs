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

namespace AnoMech.Scenarios.Uwu.WakingTitan;

// Fight time 0 is 3.0s before Titan's landing Geocrush.
public sealed class UwuWakingTitanScenario : IScenario
{
    public const float GeocrushLandingAt = 3.0f;
    public const float RockBusterAt = 19.57f;
    public static readonly float[] WeightOfTheLandAt = [24.78f, 27.81f];
    public const float JumpAt = 33.38f;
    public const float JumpLandsAt = 36.37f;
    public const float UpheavalAt = 40.91f;
    public const float UpheavalHitAt = 44.88f;
    public const float BouldersAt = 41.28f;
    public const float BoulderBurstHitAt = 47.44f;
    public const float RockThrowAt = 47.01f;
    public static readonly float[] LandslideAt = [49.19f, 53.60f];
    public const float LandslideResolves = 2.19f;
    public const float HoleBoulderAt = 49.28f;
    public const float GaolsAt = 53.31f;
    public const float HoleBurstHitAt = 55.43f;
    public const float TumultAt = 57.93f;
    public const float GraniteImpactAt = 72.09f;
    // UNVERIFIED: BossMod's reduced arena after the first jump; no source says what standing
    // outside it does.
    public const float ShrunkArenaRadius = 16f;

    // Local to the frame, Titan landing at (0,-14) and the hole on +X.
    public static readonly Vector2[] BoulderSpots = [new(11, 11), new(-11, 11), new(5, 5), new(-5, 5), new(-5, 12)];
    public static readonly Vector2 HoleSpot = new(5, 12);
    public static readonly float[] GaolSlotFractions = [0.34f, 0.56f, 0.78f];
    private const float BurstReach = 6.3f + 1.8f;
    private const float FreefireReach = 6f + 1.8f;

    public string Name => "Waking Titan";
    public IPhase Phase => UwuNativeZone.Titan;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuWakingTitanAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuWakingTitanState? LastState { get; private set; }

    private readonly UwuWakingTitanSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuWakingTitanState state = null!;
    private SimEnemy? titan;
    private SimEnemy?[] helpers = [];
    private readonly List<SimEnemy?> boulders = [];
    private SimEnemy? holeBoulder;
    private readonly SimEnemy?[] gaols = new SimEnemy?[3];
    private readonly bool[] exploded = new bool[3];

    public static Vector2 GaolSlot(int index)
    {
        var titan = new Vector2(0, -UwuTitanFrame.LandingRadius);
        return titan + (HoleSpot - titan) * GaolSlotFractions[index];
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuWakingTitanState(world.Rng, settings.Overrides);
        titan = UwuSpawn.Titan(world, new Placement(Vector3.Zero, 0));
        helpers = UwuSpawn.Helpers(world, 13);
        boulders.Clear();
        holeBoulder = null;
        System.Array.Clear(gaols);
        System.Array.Clear(exploded);
        var tank = world.Party.Get(PartyRole.MainTank);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuWakingTitanState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(GeocrushLandingAt, () => titan?.Cast(Actions.GeocrushLanding));
        world.Events.Add(8.43f, () => titan?.Cast(Actions.EarthenFury));
        world.Events.Add(RockBusterAt, () => titan?.Cast(Actions.RockBuster, tank));
        world.Events.Add(22.69f, () => titan?.Cast(Actions.MountainBuster, tank));
        WeightOfTheLand(WeightOfTheLandAt[0], state.FirstWeights, 0);
        WeightOfTheLand(WeightOfTheLandAt[1], state.SecondWeights, 4);
        world.Events.Add(JumpAt - 0.5f, () => titan?.Face(state.Frame.Titan));
        world.Events.Add(JumpAt, () =>
        {
            titan?.Cast(Actions.Geocrush, state.Frame.Titan);
            titan?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(JumpLandsAt - 0.4f, () =>
        {
            titan?.SetPosition(new Placement(state.Frame.Titan, UwuSpawn.FacingCentre(state.Frame.Titan)));
            titan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(JumpLandsAt + 0.5f, () => world.EnforceArenaBoundary(ShrunkArenaRadius, "Stood outside the shrunken arena"));
        world.Events.Add(38.82f, () => titan?.Cast(ActionId.BoulderTitan, animationLock: 0.6f));
        world.Events.Add(UpheavalAt, () => titan?.Cast(Actions.Upheaval));
        world.Events.Add(BouldersAt, () =>
        {
            foreach (var spot in BoulderSpots) boulders.Add(Boulder(spot));
        });
        world.Events.Add(RockThrowAt, RockThrow);
        world.Events.Add(HoleBoulderAt, () => holeBoulder = Boulder(HoleSpot));
        world.Events.Add(HoleBurstHitAt, () =>
        {
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                if (holeBoulder is { } boulder && gaols[i] is { } gaol && Vector3.Distance(boulder.Position, gaol.Position) <= BurstReach)
                    world.Events.Add(0.36f, () => Explode(index));
            }
        });
        for (var k = 0; k < 2; k++)
        {
            var at = LandslideAt[k];
            world.Events.Add(at, () => Landslide(tank));
        }
        world.Events.Add(GaolsAt, Gaols);
        world.Events.Add(GaolsAt + 0.78f, () =>
        {
            foreach (var gaol in gaols) gaol?.Cast(Actions.GraniteImpactLong);
        });
        for (var k = 0; k < 8; k++) world.Events.Add(TumultAt + 1.1f * k, () => titan?.Cast(Actions.Tumult));
        world.Events.Add(GraniteImpactAt, () =>
        {
            if (gaols.Where((g, i) => g != null && !exploded[i]).Any())
                world.Party.WipeAllPlayers(ActionId.GraniteImpactLong, "A gaol never exploded");
        });
    }

    private void WeightOfTheLand(float at, IReadOnlyList<PartyRole> targets, int firstHelper) => world.Events.Add(at, () =>
    {
        titan?.Cast(Actions.WeightOfTheLandTitan);
        for (var i = 0; i < targets.Count; i++)
            if (world.Party.Get(targets[i]) is { } member && member.IsAlive())
                helpers[firstHelper + i]?.Cast(Actions.WeightOfTheLand, member.Position);
    });

    private SimEnemy? Boulder(Vector2 local)
    {
        var boulder = UwuSpawn.Add(world, BNpcBaseId.BombBoulder, BNpcNameId.BombBoulder, BNpcLayoutId.BombBoulder,
            new Placement(state.Frame.World(local.X, local.Y), 0), targetable: false);
        world.Events.Add(0.57f, () => boulder?.Cast(Actions.Bury));
        world.Events.Add(2.66f, () => boulder?.Cast(Actions.BurstSparesGaoled));
        world.Events.Add(6.5f, () => boulder?.Despawn());
        return boulder;
    }

    private void RockThrow()
    {
        titan?.Cast(Actions.RockThrow, world.Party.Get(state.GaolTargets[0]));
        for (var i = 1; i < 3; i++) helpers[8 + i]?.Cast(ActionId.RockThrowHelper, world.Party.Get(state.GaolTargets[i]));
    }

    // Titan turns to his tank as he starts each set.
    private void Landslide(SimCharacter? tank)
    {
        if (titan == null) return;
        titan.Face(tank);
        titan.Cast(Actions.LandslideBossLethal);
        var offsets = Geometry.TitanLandslideOffsets.ToArray();
        for (var i = 0; i < offsets.Length; i++)
        {
            helpers[i]?.SetPosition(new Placement(titan.Position, titan.Rotation + offsets[i]));
            helpers[i]?.Cast(Actions.LandslideHelperLethal);
        }
    }

    private void Gaols()
    {
        for (var i = 0; i < 3; i++)
        {
            if (world.Party.Get(state.GaolTargets[i]) is not { } member || !member.IsAlive()) continue;
            member.SetTargetable(false);
            member.AddStatusParam(StatusId.Fetters, 0);
            member.StopMoving();
            var gaol = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.GraniteGaol, NameId: BNpcNameId.GraniteGaol,
                LayoutId: BNpcLayoutId.GraniteGaol, Level: 70, Targetable: true, EnemyList: EnemyListMode.Always,
                Visibility: SpawnVisibility.HiddenUntilPopIn, Engaged: false, Placement: new Placement(member.Position, 0)));
            gaols[i] = gaol;
            world.Events.Add(0.68f, () => gaol?.ActorControl.PopIn());
        }
    }

    // A gaol caught in an explosion bursts in turn and leaves sludge behind; its prisoner stays
    // inside, spared, until the gaol falls about 3s later.
    private void Explode(int index)
    {
        if (exploded[index] || gaols[index] is not { } gaol) return;
        exploded[index] = true;
        DiagnosticLog.Info($"[UwuWakingTitan] Gaol {index + 1} explodes.");
        gaol.CancelCast(CastCancelReason.Cancelled);
        gaol.Cast(Actions.Freefire);
        world.Events.Add(0.7f, () => UwuSpawn.Puddle(world, EObjId.GaolSludge, gaol.Position));
        world.Events.Add(3.0f, () =>
        {
            gaol.Defeat();
            if (world.Party.Get(state.GaolTargets[index]) is not { } prisoner) return;
            prisoner.RemoveStatus(StatusId.Fetters);
            prisoner.SetTargetable(true);
        });
        for (var i = 0; i < 3; i++)
        {
            var other = i;
            if (!exploded[i] && gaols[i] is { } next && Vector3.Distance(next.Position, gaol.Position) <= FreefireReach)
                world.Events.Add(0.75f, () => Explode(other));
        }
    }
}
