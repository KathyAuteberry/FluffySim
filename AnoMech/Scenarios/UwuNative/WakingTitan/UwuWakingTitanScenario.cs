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

namespace AnoMech.Scenarios.UwuNative.WakingTitan;

// Fight time 0 is 13.78s after Titan's landing Geocrush, 8s before his first Weight of the Land.
// The landing Geocrush happens in Ifrit's arena, so the scenario starts after it.
public sealed class UwuWakingTitanScenario : IScenario
{
    public const float MountainBusterAt = 5.91f;
    public static readonly float[] WeightOfTheLandAt = [8.00f, 11.03f];
    public const float JumpAt = 16.60f;
    public const float JumpLandsAt = 19.59f;
    public const float UpheavalAt = 24.13f;
    public const float UpheavalHitAt = 28.10f;
    public const float BouldersAt = 24.50f;
    public const float BoulderBurstHitAt = 30.66f;
    public const float RockThrowAt = 30.23f;
    public static readonly float[] LandslideAt = [32.41f, 36.82f];
    public const float LandslideResolves = 2.19f;
    public const float HoleBoulderAt = 32.50f;
    public const float GaolsAt = 36.53f;
    public const float HoleBurstHitAt = 38.65f;
    private const float FirstExplosionAfter = 0.36f;
    private const float NextExplosionAfter = 0.75f;
    private const float GaolFallsAfter = 1.0f;
    public const float TumultAt = 41.15f;
    public const float GraniteImpactAt = 55.31f;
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
    public float BgmSecondsAtStart => 2.9f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuWakingTitanAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuWakingTitanState? LastState { get; private set; }

    private readonly UwuWakingTitanSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuWakingTitanState state = null!;
    private SimEnemy? titan;
    private UwuGaolSludge? sludge;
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

    // The chain runs from the hole to Titan, so the gaol nearest him falls last.
    public static float GaolFallsAt(int index) => HoleBurstHitAt + FirstExplosionAfter + (2 - index) * NextExplosionAfter + GaolFallsAfter;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuWakingTitanState(world.Rng, settings.Overrides);
        titan = UwuSpawn.Titan(world, new Placement(Vector3.Zero, 0));
        sludge = new UwuGaolSludge(world, new UwuNativeUtils(world), titan);
        helpers = UwuSpawn.Helpers(world, 13);
        boulders.Clear();
        holeBoulder = null;
        System.Array.Clear(gaols);
        System.Array.Clear(exploded);
        var tank = world.Party.Get(PartyRole.MainTank);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuWakingTitanState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(MountainBusterAt, () => titan?.Cast(Actions.MountainBuster, tank));
        WeightOfTheLand(WeightOfTheLandAt[0], state.FirstWeights, 0);
        WeightOfTheLand(WeightOfTheLandAt[1], state.SecondWeights, 4);
        world.Events.Add(JumpAt - 2.24f, () =>
        {
            titan?.SetTargetable(false);
            titan?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(JumpAt, () =>
        {
            UwuArena.ShrinkArenaTo16(world);
            titan?.SetPosition(new Placement(state.Frame.Titan, UwuSpawn.FacingCentre(state.Frame.Titan)));
            titan?.Cast(Actions.Geocrush, state.Frame.Titan);
        });
        world.Events.Add(JumpLandsAt - 0.4f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(JumpLandsAt + 0.5f, () => world.EnforceArenaBoundary(ShrunkArenaRadius, "Stood outside the shrunken arena"));
        world.Events.Add(JumpAt + 5.36f, () => titan?.SetTargetable(true));
        world.Events.Add(22.04f, () => titan?.Cast(ActionId.BoulderTitan, animationLock: 0.6f));
        world.Events.Add(UpheavalAt, () => titan?.Cast(Actions.UpheavalNative));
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
                    world.Events.Add(FirstExplosionAfter, () => Explode(index));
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
            foreach (var gaol in gaols) gaol?.Cast(Actions.GraniteImpactLongNative);
        });
        for (var k = 0; k < 8; k++) world.Events.Add(TumultAt + 1.1f * k, () => titan?.Cast(Actions.Tumult));
        // The off tank has taken Titan during the Tumults.
        world.Events.Add(49.90f, () => titan?.Follow(world.Party.Get(PartyRole.OffTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach));
        world.Events.Add(GraniteImpactAt, () =>
        {
            if (gaols.Where((g, i) => g != null && !exploded[i]).Any())
                world.Party.WipeAllPlayers(ActionId.GraniteImpactLong, "A gaol never exploded");
        });
    }

    public void Tick(float delta, float elapsed) => sludge?.Advance(delta);

    private void WeightOfTheLand(float at, IReadOnlyList<PartyRole> targets, int firstHelper) => world.Events.Add(at, () =>
    {
        titan?.Cast(Actions.WeightOfTheLandTitan);
        for (var i = 0; i < targets.Count; i++)
            if (world.Party.Get(targets[i]) is { } member && member.IsAlive())
                helpers[firstHelper + i]?.Cast(Actions.WeightOfTheLandNative, member.Position);
    });

    private SimEnemy? Boulder(Vector2 local)
    {
        var boulder = UwuSpawn.Add(world, BNpcBaseId.BombBoulder, BNpcNameId.BombBoulder, BNpcLayoutId.BombBoulder,
            new Placement(state.Frame.World(local.X, local.Y), 0), targetable: false);
        world.Events.Add(0.57f, () => boulder?.Cast(Actions.BuryNative));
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
            member.AddStatus(StatusId.Fetters, statusParam: 0);
            member.StopMoving();
            var gaol = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.GraniteGaol, NameId: BNpcNameId.GraniteGaol,
                LayoutId: BNpcLayoutId.GraniteGaol, Level: 70, Targetable: true, EnemyList: EnemyListMode.Always,
                Visibility: SpawnVisibility.HiddenUntilPopIn, Engaged: false, Placement: new Placement(member.Position, 0)));
            gaols[i] = gaol;
            world.Events.Add(0.68f, () => gaol?.ActorControl.PopIn());
        }
    }

    // A gaol caught in an explosion bursts in turn, leaves sludge behind and falls, which gives its
    // prisoner a moment to get out before the sludge arms.
    private void Explode(int index)
    {
        if (exploded[index] || gaols[index] is not { } gaol) return;
        exploded[index] = true;
        DiagnosticLog.Info($"[UwuWakingTitan] Gaol {index + 1} explodes.");
        gaol.CancelCast(CastCancelReason.Cancelled);
        gaol.Cast(Actions.FreefireNative);
        world.Events.Add(0.8f, () => sludge?.Add(gaol.Position));
        world.Events.Add(GaolFallsAfter, () =>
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
                world.Events.Add(NextExplosionAfter, () => Explode(other));
        }
    }
}
