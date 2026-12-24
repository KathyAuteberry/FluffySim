using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.PrimalRoulette;

// From the second Ultima to the kill.
public sealed class UwuPrimalRouletteScenario : IScenario
{
    public const float UltimaAt = 3.5f;
    public const float AethericBoomAt = 14.66f;
    public const float OrbsAt = 20.93f;
    public const float ViscousAt = 39.82f;
    public static readonly float[] ViscousBurstsAt = [52.66f, 72.62f, 92.61f];
    // UNVERIFIED for the order Ifrit, Garuda, Titan: every primal is given the same slot length.
    public static readonly float[] PrimalsAt = [41.86f, 62.01f, 82.13f];
    public const float EnrageAt = 106.65f;
    public const float UltimaChargesAt = 108.19f;
    public const float KillAt = 113.60f;

    // Since the primal's Prepare cast.
    public const float WickedWheelAfter = 6.28f;
    public const float WickedTornadoAfter = 11.42f;
    public const float AerialBlastAfter = 13.25f;
    public const float GarudaLeavesAfter = 21.41f;
    public const float FeatherRainAfter = 22.86f;
    public const float CrimsonCycloneAfter = 6.22f;
    public const float EruptionAfter = 6.30f;
    public const float HellfireAfter = 14.29f;
    public const float IfritLeavesAfter = 22.34f;
    public static readonly float[] WeightsAfter = [4.11f, 7.17f, 10.19f];
    public const float EarthenFuryAfter = 13.28f;
    public const float TitanLeavesAfter = 21.51f;

    private const byte UltimaCharging = 5;
    private const float OrbContact = 1.5f;
    // A cast on an orb the client hasn't created yet plays no burst.
    private const float OrbSettles = 0.8f;
    private const float OrbsPullAfter = 2.9f;
    private const float OrbSpeed = 0.6f;
    private const float OrbsMeetWithin = 0.2f;
    private const float OrbSpacingPerSoaker = 0.75f;

    // UNVERIFIED: whether the clones ever take other cardinals. Any two neighbours cover the same ground.
    private static readonly Vector3[] CloneSpots = [new(19.5f, 0f, 0f), new(0f, 0f, 19.5f)];
    private static readonly Vector3 UltimaNorth = new(0f, 0f, -12f);

    // Each pair starts further apart the more players took its orb in Ultimate Annihilation, which
    // Elemental splits 2, 2, 1, 1.
    private static readonly (Vector3 Spot, Vector3 Along, int Soakers)[] OrbPairs =
    [
        (new(-8f, 0f, -8f), new(1f, 0f, -1f), 2),
        (new(8f, 0f, -8f), new(1f, 0f, 1f), 2),
        (new(8f, 0f, 8f), new(1f, 0f, -1f), 1),
        (new(-8f, 0f, 8f), new(1f, 0f, 1f), 1),
    ];

    public string Name => "Primal Roulette";
    public IPhase Phase => UwuNativeZone.Ultima;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuPrimalRouletteAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuPrimalRouletteState? LastState { get; private set; }

    private readonly UwuPrimalRouletteSettingsWindow settings = new();
    private readonly List<OrbPair> orbs = [];
    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuNativeUtils utils = null!;
    private UwuPrimalRouletteState state = null!;
    private SimEnemy? ultima, garuda, ifrit, titan;
    private SimEnemy?[] clones = [];
    private SimEnemy?[] helpers = [];

    private sealed record OrbPair(SimEnemy First, SimEnemy Second, SimTether Tether, float SpawnedAt);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuNativeUtils(world);
        state = LastState = new UwuPrimalRouletteState(world.Rng, settings.Overrides);
        orbs.Clear();

        UwuArena.SpawnUltimaFloor(world);
        ultima = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.UltimaWeapon, NameId: BNpcNameId.UltimaWeapon,
            LayoutId: BNpcLayoutId.UltimaWeapon, Level: 70, Targetable: false, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.HiddenUntilShown, Placement: new Placement(Vector3.Zero, 0), InitialModeAttributeFlags: 0x11));
        garuda = Primal(BNpcBaseId.Garuda, BNpcNameId.Garuda, BNpcLayoutId.Garuda);
        ifrit = Primal(BNpcBaseId.Ifrit, BNpcNameId.Ifrit, BNpcLayoutId.Ifrit);
        titan = Primal(BNpcBaseId.Titan, BNpcNameId.Titan, BNpcLayoutId.Titan);
        clones = CloneSpots.Select(spot => UwuSpawn.IfritClone(world, new Placement(spot, UwuSpawn.FacingCentre(spot)))).ToArray();
        helpers = UwuSpawn.Helpers(world, 13);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuPrimalRouletteState>)AiStrats[idx]).Run(state, world);

        // Once the engine has created the actors; an ActorControl sent before that is dropped.
        world.Events.Add(0.5f, () =>
        {
            utils.Awaken(ultima, true);
            utils.Awaken(garuda, false);
            utils.Awaken(ifrit, false);
            utils.Awaken(titan, false);
        });
        world.Events.Add(1.27f, () => ultima?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(3.37f, () => ultima?.SetTargetable(true));
        world.Events.Add(UltimaAt, () => ultima?.Cast(Actions.UltimaRaidwide));
        world.Events.Add(AethericBoomAt, () => ultima?.Cast(Actions.AethericBoom));
        world.Events.Add(19.50f, () => ultima?.SetTarget(party.Get(PartyRole.MainTank)));
        world.Events.Add(OrbsAt, SpawnOrbs);

        world.Events.Add(ViscousAt, () => ultima?.Cast(ActionId.ViscousAetheroplasmRoulette, animationLock: 2.1f));
        for (var i = 0; i < ViscousBurstsAt.Length; i++)
        {
            var target = state.ViscousTargets[i];
            var helper = i;
            var duration = 12f + 20f * i;
            world.Events.Add(40.66f, () => party.Get(target)?.AddStatus(StatusId.ViscousAetheroplasm, duration));
            world.Events.Add(ViscousBurstsAt[i], () =>
            {
                if (party.Get(target) is { } holder && holder.IsAlive()) helpers[helper]?.Cast(Actions.ViscousAetheroplasmNative, holder);
            });
        }

        for (var i = 0; i < PrimalsAt.Length; i++)
        {
            var at = PrimalsAt[i];
            switch (state.Order[i])
            {
                case UwuPrimal.Garuda: Garuda(at); break;
                case UwuPrimal.Ifrit: Ifrit(at); break;
                case UwuPrimal.Titan: Titan(at); break;
            }
        }

        world.Events.Add(102.20f, () =>
        {
            ultima?.SetTargetable(false);
            ultima?.SetTarget(null);
            ultima?.StopMoving();
            ultima?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(104.43f, () =>
        {
            ultima?.SetPosition(new Placement(UltimaNorth, 0));
            ultima?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(106.50f, () => ultima?.SetTargetable(true));
        world.Events.Add(EnrageAt, () => ultima?.Cast(ActionId.UltimaAfterRoulette));
        // Without its charging state Ultima freezes in the last frame of the action before.
        world.Events.Add(UltimaChargesAt, () => ultima?.SetModelState(UltimaCharging));
        // Simplified: Ultima falls here whatever the party did, before its gauge starts killing players.
        world.Events.Add(KillAt, () => ultima?.Defeat());
        world.Events.Add(116f, () => { });
    }

    // The revealed arena is director state a run inherits from the previous one, so a run that is
    // the first Ultima scenario since zone-in has to reveal it itself.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var instanceUtils = new UwuNativeUtils(instanceWorld);
        instanceWorld.Party.LimitBreak.Set(3f);
        instanceWorld.Events.Add(1f, () =>
        {
            instanceUtils.UpdateArena(1);
            instanceUtils.UpdateArena(2);
            instanceUtils.UpdateArena(4);
        });
        instanceWorld.Events.Add(UltimaChargesAt, () => UwuArena.StartUltimaCharge(instanceWorld));
        instanceWorld.Events.Add(109.71f, () => instanceUtils.UpdateArena(8));
        instanceWorld.Events.Add(KillAt, () => UwuArena.EndUltimaCharge(instanceWorld));
    }

    public void Tick(float delta, float elapsed)
    {
        for (var i = orbs.Count - 1; i >= 0; i--)
        {
            var pair = orbs[i];
            if (elapsed < pair.SpawnedAt + OrbSettles) continue;
            if (Vector3.Distance(pair.First.Position, pair.Second.Position) <= OrbsMeetWithin)
            {
                Burst(pair, pair.First, pair.Second, Actions.FusionBurst);
                orbs.RemoveAt(i);
            }
            else if (Touched(pair.First) || Touched(pair.Second))
            {
                var (touched, partner) = Touched(pair.First) ? (pair.First, pair.Second) : (pair.Second, pair.First);
                Burst(pair, touched, partner, Actions.UltimaplasmBurst);
                orbs.RemoveAt(i);
            }
        }
    }

    private SimEnemy? Primal(uint baseId, uint nameId, uint layoutId) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: baseId, NameId: nameId, LayoutId: layoutId, Level: 70, Targetable: false, EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.HiddenUntilShown, Placement: new Placement(Vector3.Zero, 0)));

    private bool Touched(SimEnemy orb)
        => party.ActiveMembers().Any(m => m.IsAlive() && Vector3.Distance(m.Position, orb.Position) <= OrbContact + orb.HitboxRadius);

    private void Burst(OrbPair pair, SimEnemy orb, SimEnemy partner, Core.EnemyActions.EnemyAction action)
    {
        pair.Tether.Despawn();
        partner.Despawn();
        orb.StopMoving();
        orb.Cast(action);
        world.Events.Add(1.5f, () => orb.Despawn());
    }

    private void SpawnOrbs()
    {
        foreach (var (spot, along, soakers) in OrbPairs)
        {
            var offset = along * OrbSpacingPerSoaker * soakers;
            if (Orb(spot - offset) is not { } first || Orb(spot + offset) is not { } second) continue;
            orbs.Add(new OrbPair(first, second, world.Tether(second, first, TetherId.Aetheroplasm), world.Events.Elapsed));
            world.Events.Add(OrbsPullAfter, () =>
            {
                if (!orbs.Any(pair => pair.First == first)) return;
                first.MoveTo(spot, OrbSpeed);
                second.MoveTo(spot, OrbSpeed);
            });
        }
    }

    private SimEnemy? Orb(Vector3 position) => UwuSpawn.Add(world, BNpcBaseId.Ultimaplasm, BNpcNameId.Ultimaplasm,
        BNpcLayoutId.RouletteUltimaplasm, new Placement(position, 0), targetable: false);

    private void Garuda(float at)
    {
        world.Events.Add(at, () => ultima?.Cast(ActionId.PostUltimatePredation1, animationLock: 2.1f));
        world.Events.Add(at + 4.22f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(at + WickedWheelAfter, () => garuda?.Cast(Actions.WickedWheelAwaken));
        world.Events.Add(at + WickedTornadoAfter, () => helpers[12]?.Cast(Actions.WickedTornado));
        world.Events.Add(at + AerialBlastAfter, () => garuda?.Cast(Actions.AerialBlast));
        world.Events.Add(at + GarudaLeavesAfter, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        utils.FeatherRain([() => helpers[7], () => helpers[8], () => helpers[9], () => helpers[10], () => helpers[11]],
            at + GarudaLeavesAfter, at + FeatherRainAfter);
    }

    private void Ifrit(float at)
    {
        world.Events.Add(at, () => ultima?.Cast(ActionId.PostUltimatePredation2, animationLock: 2.1f));
        world.Events.Add(at + 4.10f, () =>
        {
            ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            foreach (var clone in clones) clone?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(at + CrimsonCycloneAfter, () =>
        {
            foreach (var clone in clones) clone?.Cast(Actions.CrimsonCyclone);
        });
        world.Events.Add(at + EruptionAfter, () => ifrit?.Cast(ActionId.EruptionIfrit, animationLock: 2.4f));
        for (var i = 0; i < state.EruptionTargets.Count; i++)
        {
            var helper = 3 + i;
            var target = state.EruptionTargets[i];
            utils.EruptionPuddle(() => helpers[helper], () => party.Get(target), at + EruptionAfter);
        }
        world.Events.Add(at + HellfireAfter, () => ifrit?.Cast(Actions.Hellfire));
        world.Events.Add(at + IfritLeavesAfter, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void Titan(float at)
    {
        world.Events.Add(at, () => ultima?.Cast(ActionId.PostUltimatePredation3, animationLock: 2.1f));
        for (var set = 0; set < WeightsAfter.Length; set++)
        {
            var targets = state.Weights[set];
            var first = 3 + set % 2 * 4;
            world.Events.Add(at + WeightsAfter[set], () =>
            {
                for (var i = 0; i < targets.Count; i++)
                    if (party.Get(targets[i]) is { } member && member.IsAlive())
                        helpers[first + i]?.Cast(Actions.WeightOfTheLandNative, member.Position);
            });
        }
        world.Events.Add(at + 11.17f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(at + EarthenFuryAfter, () => titan?.Cast(Actions.EarthenFury));
        world.Events.Add(at + TitanLeavesAfter, () => titan?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }
}
