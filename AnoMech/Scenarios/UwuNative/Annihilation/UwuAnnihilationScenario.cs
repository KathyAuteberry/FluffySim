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

namespace AnoMech.Scenarios.UwuNative.Annihilation;

// Fight time 0 is 2.5 s before Ultimate Annihilation; the run hands over where Ultimate
// Suppression's scenario starts. Timed to seven retail pulls.
public sealed class UwuAnnihilationScenario : IScenario
{
    public const float AnnihilationAt = 2.5f;
    public static readonly float[] WeightsAt = [A(11.81f), A(14.92f), A(17.82f)];
    public static readonly float FlamingCrushAt = A(16.86f);
    public static readonly float[] EyeOfTheStormAt = [A(15.06f), A(32.07f), A(49.07f)];
    public static readonly float[] MesohighTetherAt = [A(15.06f), A(32.44f)];
    public static readonly float[] MesohighAt = [A(20.04f), A(37.44f)];
    public const float SuperCycloneAfterMesohigh = 1.0f;
    public static readonly float[] OrbsAt = [A(18.30f), A(24.28f), A(30.29f), A(36.32f)];
    public static readonly float InfernoHowlAt = A(19.07f);
    // Garuda's shriek marks where the feathers will fall. She is still in Mesohigh's animation until just before it.
    public static readonly float[] FeatherRainTargetAt = [A(22.10f), A(39.55f)];
    public static readonly float[] FeatherRainAt = [A(23.67f), A(41.05f)];
    public static readonly float CrimsonCycloneAt = A(26.29f);
    // Woken Ifrit's dash leaves a cross through the centre from the two cardinals beside his corner.
    public static readonly float CrimsonCycloneCrossAt = A(31.35f);
    public static readonly float[] LandslideAt = [A(27.89f), A(30.15f)];
    public static readonly float TankPurgeAt = A(36.32f);
    public static readonly float[] UltimaLeavesAt = [A(7.48f), A(44.34f)];
    public static readonly float HomingLasersAt = A(52.81f);
    public static readonly float EndAt = A(55.9f);
    public static readonly Vector3 OrbSpot = new(2f, 0f, -4f);
    public static readonly Vector3 UltimaNorth = new(0f, 0f, -11f);
    public static readonly Vector3 GarudaSouth = new(0f, 0f, 19.5f);
    private const float SearingWindSeconds = 30f;
    private const float OrbContact = 1.5f;
    // UNVERIFIED: an untouched orb bursting on its own.
    private const float OrbBurstsAfter = 5f;
    // A cast on an orb the client hasn't created yet plays no burst.
    private const float OrbSettles = 0.8f;

    private static float A(float sinceAnnihilation) => AnnihilationAt + sinceAnnihilation;

    public string Name => "Ultimate Annihilation";
    public IPhase Phase => UwuNativeZone.Ultima;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuAnnihilationAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuAnnihilationState? LastState { get; private set; }

    private readonly UwuAnnihilationSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuAnnihilationState state = null!;
    private SimEnemy? ultima, titan, ifrit, garuda;
    private SimEnemy?[] helpers = [];
    private readonly List<(SimEnemy? Orb, float SpawnedAt, float BurstsAt)> orbs = [];
    private SimTether? mesohigh;
    private PartyRole ultimaTank;

    public static Vector3 TitanCorner(UwuAnnihilationState state) => new(-13.7f * state.Side, 0f, 13.7f);
    public static Vector3 IfritCorner(UwuAnnihilationState state) => new(13.7f * state.Side, 0f, 13.7f);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuAnnihilationState(world.Rng, settings.Overrides);
        orbs.Clear();
        mesohigh = null;
        var party = world.Party;

        UwuArena.SpawnUltimaFloor(world);
        ultima = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.UltimaWeapon, NameId: BNpcNameId.UltimaWeapon,
            LayoutId: BNpcLayoutId.UltimaWeapon, Level: 70, Targetable: true, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible, Placement: new Placement(UltimaNorth, 0), InitialModeAttributeFlags: 0x11));
        titan = UwuSpawn.Titan(world, new Placement(TitanCorner(state), UwuSpawn.FacingCentre(TitanCorner(state))), targetable: false);
        ifrit = UwuSpawn.Ifrit(world, new Placement(IfritCorner(state), UwuSpawn.FacingCentre(IfritCorner(state))), SpawnVisibility.HiddenUntilShown);
        garuda = UwuSpawn.Garuda(world, new Placement(GarudaSouth, UwuSpawn.FacingCentre(GarudaSouth)), targetable: false);
        helpers = UwuSpawn.Helpers(world, 13);
        var utils = new UwuNativeUtils(world);
        var ifritMechanics = new UwuIfritMechanics(world);

        ultimaTank = PartyRole.MainTank;
        if (ultima != null) ultima.Provoked += TakenOverBy;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuAnnihilationState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.5f, () =>
        {
            utils.Awaken(ultima, true);
            utils.Awaken(titan, false);
            utils.Awaken(ifrit, false);
            utils.Awaken(garuda, false);
        });
        world.Events.Add(AnnihilationAt, () => ultima?.Cast(ActionId.UltimateAnnihilation, animationLock: 3.1f));
        world.Events.Add(0.6f, () => ultima?.SetTarget(party.Get(ultimaTank), follow: false));

        utils.JumpTo(ultima, UltimaLeavesAt[0], new Placement(UltimaNorth, 0));
        world.Events.Add(WeightsAt[0], () => party.Get(state.FlamingCrushTarget)?.AttachLockonVfx(LockonId.FlamingCrush));
        for (var set = 0; set < WeightsAt.Length; set++)
        {
            var targets = state.Weights[set];
            var first = set * 4;
            world.Events.Add(WeightsAt[set], () =>
            {
                if (first == 0) titan?.Cast(Actions.WeightOfTheLandTitan);
                for (var i = 0; i < targets.Count; i++)
                    if (party.Get(targets[i]) is { } member && member.IsAlive())
                        helpers[(first + i) % helpers.Length]?.Cast(Actions.WeightOfTheLandNative, member.Position);
            });
        }
        world.Events.Add(FlamingCrushAt, () => ifrit?.Cast(Actions.FlamingCrush, party.Get(state.FlamingCrushTarget)));

        foreach (var at in EyeOfTheStormAt) world.Events.Add(at, () => helpers[12]?.Cast(Actions.EyeOfTheStormNative));
        for (var k = 0; k < MesohighTetherAt.Length; k++)
        {
            world.Events.Add(MesohighTetherAt[k], () => mesohigh = world.Tether(garuda, End.Passable(), TetherId.Mesohigh));
            world.Events.Add(MesohighAt[k], ResolveMesohigh);
        }

        foreach (var at in OrbsAt) world.Events.Add(at, SpawnOrb);

        world.Events.Add(IfritCornerShownAt, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(InfernoHowlAt, () => ifritMechanics.SearingWind(ifrit, helpers[11], state.SearingWindHealer, SearingWindSeconds));
        foreach (var at in FeatherRainTargetAt) world.Events.Add(at, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        for (var k = 0; k < FeatherRainAt.Length; k++)
            utils.FeatherRain([() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]],
                FeatherRainTargetAt[k], FeatherRainAt[k]);
        world.Events.Add(CrimsonCycloneAt, () => ifrit?.Cast(Actions.CrimsonCyclone));
        world.Events.Add(CrimsonCycloneCrossAt, CrimsonCycloneCross);
        world.Events.Add(LandslideAt[0], () => titan?.Cast(ActionId.LandslideTitan, animationLock: 4.1f));
        utils.LandslideLines(() => titan, [() => helpers[5], () => helpers[6], () => helpers[7], () => helpers[8], () => helpers[9]], LandslideAt[0], LandslideType.Normal);
        utils.LandslideLines(() => titan, [() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]], LandslideAt[1], LandslideType.Awaken);
        world.Events.Add(TankPurgeAt, () => ultima?.Cast(Actions.TankPurge));
        utils.JumpTo(ultima, UltimaLeavesAt[1], new Placement(new Vector3(0f, 0f, -2.5f), 0));
        world.Events.Add(HomingLasersAt, () => ultima?.Cast(Actions.HomingLasers, party.Get(ultimaTank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank)));
        world.Events.Add(EndAt, () => { });
    }

    // The revealed arena is director state a run inherits from the previous one, so a run that is
    // the first Ultima scenario since zone-in has to reveal it itself.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var instanceUtils = new UwuNativeUtils(instanceWorld);
        instanceWorld.Events.Add(1f, () =>
        {
            instanceUtils.UpdateArena(1);
            instanceUtils.UpdateArena(2);
        });
    }

    private void TakenOverBy(SimCharacter by)
    {
        if (by is not ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } member || !by.IsAlive()) return;
        ultimaTank = member.Role;
        ultima?.SetTarget(by, follow: false);
    }

    // Ifrit appears in his corner shortly before Inferno Howl.
    public static readonly float IfritCornerShownAt = A(16.90f);

    public void Tick(float delta, float elapsed)
    {
        for (var i = orbs.Count - 1; i >= 0; i--)
        {
            var (orb, spawnedAt, burstsAt) = orbs[i];
            if (orb is null) { orbs.RemoveAt(i); continue; }
            if (elapsed < spawnedAt + OrbSettles) continue;
            var touched = world.Party.ActiveMembers().Any(m => m.IsAlive() && Vector3.Distance(m.Position, orb.Position) <= OrbContact + orb.HitboxRadius);
            if (!touched && elapsed < burstsAt) continue;
            orb.Cast(Actions.AetheroplasmBurst);
            world.Events.Add(1.5f, () => orb.Despawn());
            orbs.RemoveAt(i);
        }
    }

    private void CrimsonCycloneCross()
    {
        const float Edge = 19.37f;
        Vector3[] from = [new(0f, 0f, Edge), new(Edge * state.Side, 0f, 0f)];
        for (var i = 0; i < from.Length; i++)
        {
            helpers[5 + i]?.SetPosition(new Placement(from[i], UwuSpawn.FacingCentre(from[i])));
            helpers[5 + i]?.Cast(Actions.CrimsonCycloneCross);
        }
    }

    private void SpawnOrb()
    {
        var orb = UwuSpawn.Add(world, BNpcBaseId.Aetheroplasm, BNpcNameId.Aetheroplasm, BNpcLayoutId.AnnihilationAetheroplasm,
            new Placement(OrbSpot, 0), targetable: false);
        orbs.Add((orb, world.Events.Elapsed, world.Events.Elapsed + OrbBurstsAfter));
    }

    private void ResolveMesohigh()
    {
        if (mesohigh is not { } tether) return;
        tether.Resolved = true;
        var holder = tether.B;
        garuda?.Cast(Actions.AnnihilationMesohigh, holder);
        tether.Despawn();
        mesohigh = null;
        if (holder is null) return;
        var at = holder.Position;
        world.Events.Add(SuperCycloneAfterMesohigh, () =>
        {
            helpers[10]?.SetPosition(at);
            helpers[10]?.Cast(Actions.AnnihilationSuperCyclone);
        });
    }
}
