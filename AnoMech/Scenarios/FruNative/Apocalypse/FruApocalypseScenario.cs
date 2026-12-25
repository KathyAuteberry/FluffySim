using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.FruNative.Apocalypse;

public sealed class FruApocalypseScenario : IScenario, IMultiplayerOverlay
{
    private static readonly float[] WaveTimes = [33.28f, 35.29f, 37.3f, 39.31f, 41.32f, 43.33f];
    private const float ExplosionShownSeconds = .3f;
    public bool SupportsMultiplayer => true;
    public string Name => "Apocalypse";
    public string DisplayNameOverride => "P3 Apocalypse";
    public bool IsIncomplete => true;
    public bool EnablePhaseBgm => true;
    public IPhase Phase => FruZone.P3;
    public float BgmSecondsAtStart => 115.59f;
    public IReadOnlyList<IScenarioAi> AiStrats => [new FruApocalypseAi(), new FruApocalypseElementalAi()];
    public FruApocalypseStateOverrides Overrides { get; } = new();
    public object SettingsOverrides => Overrides;
    public FruApocalypseState? LastState { get; private set; }
    public bool SupportsLearnMode => true;
    public IReadOnlyList<LearnMarker> LearnTimeline { get; } =
    [
        new(22.87f, "Water 1"), new(24.95f, "Spirit Taker"), new(33.28f, "Apocalypse"), new(36.03f, "Dark Eruption"),
        new(41.86f, "Water 2"), new(44.1f, "Darkest Dance"), new(46.9f, "Knockback"), new(50.86f, "Water 3"),
    ];
    public LearnSheet? LearnSheet { get; private set; }
    public FruApocalypseLights? Lights { get; private set; }
    public bool Completed { get; private set; }
    public int ResolvedWaves { get; private set; }
    public int ResolvedWaters { get; private set; }
    public PartyRole? DanceTarget { get; private set; }
    // Where she is, or will land while she is in the air for Darkest Dance.
    public Vector3 BossPosition => danceLanding ?? boss?.Position ?? Vector3.Zero;
    private Vector3? danceLanding;
    private SimWorld world = null!;
    private SimEnemy boss = null!;
    private FruApocalypseState state = null!;
    private readonly List<SimEnemy> actors = [];
    private readonly SimEnemy[] helpers = new SimEnemy[64];
    private int helperIndex;
    private readonly List<SimEventObject?> centerLights = [];
    private readonly SimEventObject?[] spokeLights = new SimEventObject?[8];
    private static readonly float[] LightBeatTimes = [22.1f, 24.11f, 26.12f, 28.12f, 30.13f];
    private const uint LightBeatState = 4;
    // Bit n plays the light's timeline n; a spoke light curls toward its own right or left.
    private const uint CenterLightMask = 0x1;
    private const uint ClockwiseLightMask = 0x10;
    private const uint ClockwiseLastLightMask = 0x20;
    private const uint CounterclockwiseLightMask = 0x40;
    private const uint CounterclockwiseLastLightMask = 0x80;
    public bool UsePracticeLightOverlay { get; set; } = true;
    private bool practiceLightOverlay = true;
    private readonly List<(float Time, uint Action)> resolutions = [];
    public IReadOnlyList<(float Time, uint Action)> Resolutions => resolutions;
    public IReadOnlyList<Vector3> CurrentPulse { get; private set; } = [];
    public float LightElapsed { get; private set; } = -1;
    public IReadOnlyList<Vector3> LightPositions
    {
        get
        {
            if (!HasLightTelegraphs || Lights is not { } pattern) return [];
            var lights = new List<Vector3>();
            for (var pair = 0; pair < 3; pair++)
            {
                var elapsed = LightElapsed - (pair == 2 ? 2 : 0);
                if (elapsed < 0) continue;
                var outward = pair == 0 ? 1 : Math.Clamp(elapsed / 2, 0, 1);
                var travel = pair == 0 ? elapsed : MathF.Max(0, elapsed - 2);
                var p = FruApocalypseState.Direction((pattern.Axis + (pattern.Clockwise ? 1 : -1) * travel / 2) * MathF.PI / 4) * 14 * outward;
                lights.Add(p); lights.Add(-p);
            }
            return lights;
        }
    }
    public bool HasLightTelegraphs => LightElapsed >= 0 && LightElapsed < 10;
    public IReadOnlyList<Vector3> CurrentExplosion { get; private set; } = [];
    public void DrawSettings()
    {
        ImGui.TextWrapped("Mana Permaswap / Coloured Apocalypse. Read the initial exterior lights and follow their rotation; swaps remain permanent. Use Practice invulnerability when baiting Darkest Dance.");
        if (ImGui.Checkbox("Local Apocalypse light/trail overlay", ref practiceLightOverlay)) UsePracticeLightOverlay = practiceLightOverlay;
        ImGui.Checkbox("Advanced / Exact Pattern Overrides", ref advanced); Overrides.Advanced = advanced;
        if (!advanced)
        {
            var water = Overrides.PracticeWater is { } w ? (int)w + 1 : 0;
            if (ImGui.Combo("Practice Water Assignment", ref water, "Random\0No Water\0Short Water\0Medium Water\0Long Water\0")) Overrides.PracticeWater = water == 0 ? null : (ApocalypseWater)(water - 1);
            var swap = (int)Overrides.SwapPractice;
            if (ImGui.Combo("Swap Practice", ref swap, "Random\0Force player swap (H2/D4 ineligible)\0Force no player swap\0")) Overrides.SwapPractice = (ApocalypseSwapPractice)swap;
        }
        var rotation = Overrides.Clockwise is null ? 0 : Overrides.Clockwise.Value ? 1 : 2;
        if (ImGui.Combo("Apocalypse Rotation", ref rotation, "Random\0Clockwise\0Counterclockwise\0")) Overrides.Clockwise = rotation == 0 ? null : rotation == 1;
        if (!advanced) return;
        Overrides.WaterPermutation = Slider("Water permutation", Overrides.WaterPermutation, 2519);
        Overrides.InitialAxis = Slider("First lights N/S, NE/SW, E/W, SE/NW", Overrides.InitialAxis, 3);
        var spirit = Overrides.SpiritTarget is { } t ? (int)t : -1;
        if (ImGui.SliderInt("Spirit Taker seat (-1 random)", ref spirit, -1, 7)) Overrides.SpiritTarget = spirit < 0 ? null : (PartyRole)spirit;
        var tank = Overrides.BaitTank is { } b ? (int)b : -1;
        if (ImGui.SliderInt("Dance bait seat (-1 PLD > ST; exact must match priority)", ref tank, -1, 1)) Overrides.BaitTank = tank < 0 ? null : (PartyRole)tank;
    }
    private bool advanced;
    private static int? Slider(string label, int? value, int max) { var v = value ?? -1; return ImGui.SliderInt(label + " (-1 random)", ref v, -1, max) ? v < 0 ? null : v : value; }
    public IReadOnlyList<string> SettingsConflicts => !Overrides.Advanced && Overrides.SwapPractice == ApocalypseSwapPractice.Swap && (Plugin.MainWindow?.SelectedRoleOverride ?? Plugin.Game.World.Party.PlayerRole) is PartyRole.ShieldHealer or PartyRole.CasterDps ? ["H2 and D4 are lowest priority and never swap."] : [];
    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam; world.PracticeInvulnerability.Start(); Completed = false; ResolvedWaters = 0; ResolvedWaves = 0; DanceTarget = null; danceLanding = null; actors.Clear(); resolutions.Clear(); CurrentPulse = []; CurrentExplosion = []; LightElapsed = -1;
        var paladin = world.Party.ActiveMembers().FirstOrDefault(m => m.Proxy?.ClassJob == 19);
        state = LastState = new(world.Rng, Overrides, world.Party.PlayerRole, paladin is ISimPartyMember pm ? pm.Role : PartyRole.OffTank);
        Lights = state.Lights;
        LearnSheet = BuildLearnSheet(world.Party.PlayerRole);
        helperIndex = 0;
        world.Events.Add(0, () =>
        {
            boss = Spawn(FruConstants.BNpcBaseId.OracleOfDarkness, Vector3.Zero, true);
            for (var i = 0; i < helpers.Length; i++) helpers[i] = Spawn(FruConstants.BNpcBaseId.Helper, Vector3.Zero);
        });
        world.Events.Add(2.1f, () => boss.Cast(FruApocalypseActions.Refrain));
        world.Events.Add(7.2f, () =>
        {
            boss.Cast(FruApocalypseActions.WaterCast);
            foreach (var role in FruApocalypseState.Roles.Where(r => state.Order(r) > 0)) world.Party.Get(role)!.AttachLockonVfx(62, 43.7f, persistent: false);
        });
        world.Events.Add(12.2f, () =>
        {
            foreach (var role in FruApocalypseState.Roles.Where(r => state.Order(r) > 0))
            { var target = world.Party.Get(role)!; Helper(target.Position).Cast(new EnemyAction(40272), target); }
        });
        world.Events.Add(12.8f, AssignWater);
        world.Events.Add(15.36f, () => boss.Cast(FruApocalypseActions.Apocalypse));
        world.Events.Add(15.6f, SpawnLights);
        world.Events.Add(17.78f, () => ShowStack(1));
        world.Events.Add(20.11f, () => world.Map.AddEffect(0x00200010, 0x29));
        world.Events.Add(21.5f, () => boss.Cast(FruApocalypseActions.SpiritCast));
        world.Events.Add(22, () => LightElapsed = 0);
        for (var beat = 0; beat < LightBeatTimes.Length; beat++)
        {
            var lit = beat;
            world.Events.Add(LightBeatTimes[beat], () => BeatLights(lit));
        }
        world.Events.Add(22.87f, () => ResolveWater(1));
        world.Events.Add(24.95f, ResolveSpirit);
        world.Events.Add(26, () => boss.MoveTo(Vector3.Zero, 12));
        world.Events.Add(30.95f, () =>
        {
            boss.Cast(FruApocalypseActions.EruptionCast);
            foreach (var member in world.Party.ActiveMembers()) member.AttachLockonVfx(139, 5, persistent: false);
        });
        for (var wave = 0; wave < WaveTimes.Length; wave++)
        {
            var resolved = wave;
            world.Events.Add(WaveTimes[wave], () => ResolveWave(resolved));
        }
        world.Events.Add(35.78f, () => ShowStack(2));
        world.Events.Add(36.03f, ResolveSpreads);
        world.Events.Add(38.65f, () => boss.Cast(FruApocalypseActions.DanceCast));
        world.Events.Add(41.86f, () => ResolveWater(2));
        world.Events.Add(44.1f, ResolveDance);
        world.Events.Add(45.18f, () => danceLanding = null);
        world.Events.Add(45.23f, () => world.Map.AddEffect(0x00080001, 0x29));
        world.Events.Add(45.43f, RemoveLights);
        world.Events.Add(45.78f, () => ShowStack(3));
        world.Events.Add(46.9f, () => { resolutions.Add((world.Events.Elapsed, 40183)); boss.Cast(FruApocalypseActions.Knockback); });
        world.Events.Add(50.86f, () => ResolveWater(3));
        world.Events.Add(51.2f, () => boss.Cast(FruApocalypseActions.Pulsar));
        world.Events.Add(58, () => { Cleanup(); Completed = true; });
        if (selectedAi is { } index) ((IScenarioAi<FruApocalypseState>)AiStrats[index]).Run(state, world);
    }
    private static readonly float[] WaterAt = [22.87f, 41.86f, 50.86f];
    private LearnSheet BuildLearnSheet(PartyRole role)
    {
        var swapped = FruApocalypseState.Swappers(state.Water)[(int)role];
        var rows = new List<LearnSheetRow>
        {
            new(12.8f, 14f, 0, ["Swap", swapped ? "You swap" : "You stay", swapped ? "Your partner has the same water: change light party" : "Keep your light party"]),
        };
        if (state.Order(role) is var order and > 0)
            rows.Add(new(12.8f, WaterAt[order - 1], 2461, [$"Water {order}", "Spell-in-Waiting: Dark Water III", "A four-player stack on you: your group stacks on you"]));
        rows.Add(new(30.95f, 36.03f, 0, ["Dark Eruption", "Everyone", "Spread on the safe lane"], Pauses: false));
        if (role == state.BaitTank)
            rows.Add(new(38.65f, 44.1f, 0, ["Darkest Dance", "You bait", "Run out farthest from the boss and invuln"]));
        return new LearnSheet(["Mechanic", "Your part", "Means"], rows.OrderBy(r => r.ResolvesAt).ToList());
    }
    private SimEnemy Spawn(uint id, Vector3 position, bool visible = false)
    {
        var actor = world.SpawnEnemy(new EnemySpawnConfig(id, FruConstants.BNpcNameId.OracleOfDarkness, Level: 100, Targetable: visible,
            EnemyList: visible ? EnemyListMode.Always : EnemyListMode.Never, Visibility: visible ? SpawnVisibility.Visible : SpawnVisibility.InvisibleHelper, Placement: new(position, MathF.PI),
            Appearance: visible ? new NpcAppearance(65537, 4295237459) : null)) ?? throw new InvalidOperationException("Could not spawn Apocalypse actor.");
        actors.Add(actor); return actor;
    }
    private SimEnemy Helper(Vector3 position)
    {
        var helper = helpers[helperIndex++]; helper.SetPosition(position); return helper;
    }
    private void AssignWater()
    {
        foreach (var role in FruApocalypseState.Roles)
            if (state.Order(role) > 0)
            {
                var member = world.Party.Get(role)!;
                member.AddStatus(2461, state.Order(role) switch { 1 => 10, 2 => 29, _ => 38 });

            }
    }
    private void ShowStack(int order)
    {
        foreach (var role in FruApocalypseState.Roles.Where(r => state.Order(r) == order)) world.Party.Get(role)!.AttachLockonVfx(184, 5.1f, persistent: false);
    }
    private void ResolveWater(int order)
    {
        var targets = FruApocalypseState.Roles.Where(r => state.Order(r) == order).Select(r => world.Party.Get(r)!).ToArray();
        foreach (var member in world.Party.ActiveMembers())
            if (targets.All(t => Vector3.Distance(t.Position, member.Position) <= 6)) member.Die(40271, "Overlapping Water stacks");
        foreach (var role in FruApocalypseState.Roles.Where(r => state.Order(r) == order))
        {
            var target = world.Party.Get(role)!; target.RemoveStatus(2461);

            var helper = Helper(target.Position); helper.Cast(FruApocalypseActions.Water with
            {
                Effects = FruApocalypseActions.Water.Effects.Append(new ResolveEffect(ctx =>
                { if (ctx.Hits.Count != 4) foreach (var hit in ctx.Hits) ctx.Kill(hit, "Water requires exactly four players"); })).ToArray(),
            }, target);
        }
        ++ResolvedWaters; resolutions.Add((world.Events.Elapsed, 40271));
    }
    private void ResolveSpirit()
    {
        var target = world.Party.Get(state.SpiritTarget)!;
        boss.LeapAt(world, FruApocalypseActions.Spirit, target, FruOracleLeaps.SpiritTaker);
        resolutions.Add((world.Events.Elapsed, 40289));
    }
    private void ResolveSpreads()
    {
        foreach (var member in world.Party.ActiveMembers()) Helper(member.Position).Cast(FruApocalypseActions.Eruption, member);
        resolutions.Add((world.Events.Elapsed, 40274));
    }
    // Center lights face the first spokes.
    private void SpawnLights()
    {
        var centerRotation = -state.Axis * MathF.PI / 4;
        centerLights.Clear();
        centerLights.Add(SpawnLight(0, new(Vector3.Zero, centerRotation)));
        centerLights.Add(SpawnLight(1, new(Vector3.Zero, centerRotation + MathF.PI)));
        var spokeTangent = state.Clockwise ? MathF.PI / 2 : -MathF.PI / 2;
        for (var spoke = 0; spoke < spokeLights.Length; spoke++)
            spokeLights[spoke] = SpawnLight(2 + spoke, new(FruApocalypseState.SpokePosition(spoke), spokeTangent - spoke * MathF.PI / 4));
    }
    private SimEventObject? SpawnLight(int index, Placement placement) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = FruConstants.ApocalypseLightEObjId,
        Placement = placement,
        EventId = FruConstants.DirectorEventId,
        TargetableStatus = 5,
        TimelineState = 4,
        Arg2 = (0x40 + (uint)index) << 16 | 3,
    });
    private void BeatLights(int beat)
    {
        if (beat < 2) foreach (var light in centerLights) light?.PlayBeat(LightBeatState, CenterLightMask);
        var last = beat == LightBeatTimes.Length - 1;
        var mask = state.Clockwise
            ? last ? ClockwiseLastLightMask : ClockwiseLightMask
            : last ? CounterclockwiseLastLightMask : CounterclockwiseLightMask;
        foreach (var step in FruApocalypseState.LitSteps(beat))
        {
            spokeLights[state.Spoke(step)]?.PlayBeat(LightBeatState, mask);
            spokeLights[(state.Spoke(step) + 4) % 8]?.PlayBeat(LightBeatState, mask);
        }
    }
    private void RemoveLights()
    {
        foreach (var light in centerLights.Concat(spokeLights)) light?.Despawn();
        centerLights.Clear();
        Array.Clear(spokeLights);
    }
    private void ResolveWave(int wave)
    {
        CurrentExplosion = state.Wave(wave);
        foreach (var p in CurrentExplosion) Helper(p).Cast(FruApocalypseActions.Explosion);
        ++ResolvedWaves; resolutions.Add((world.Events.Elapsed, 40297));
    }
    private void ResolveDance()
    {
        var target = world.Party.ActiveMembers().MaxBy(m => Vector3.DistanceSquared(m.Position, boss.Position))!;
        DanceTarget = ((ISimPartyMember)target).Role;
        var position = target.Position;
        foreach (var hit in world.Party.Find.InsideCircle(position, 8))
            if (hit != target || !((ISimPartyMember)target).Role.IsTank() || !(target == world.Party.Player && world.PracticeInvulnerability.Active) && !new ushort[] { 82, 409, 810, 1836 }.Any(target.HasStatus)) hit.Die(40182, "Darkest Dance requires an isolated invulnerable tank");
        danceLanding = FruOracleLeaps.Dance.Landing(boss.Position, position);
        boss.LeapAt(world, FruApocalypseActions.Dance, target, FruOracleLeaps.Dance);
        resolutions.Add((world.Events.Elapsed, 40182));
    }
    public void Tick(float delta, float elapsed)
    {
        if (!Completed) TickOverlay(elapsed);
    }
    public MpMessage? BuildOverlayMessage() => Lights is { } lights ? new FruApocalypseOverlayMessage(lights.Axis, lights.Clockwise) : null;
    public void ApplyOverlayMessage(MpMessage message)
    {
        if (message is FruApocalypseOverlayMessage overlay) Lights = new(((overlay.Axis % 4) + 4) % 4, overlay.Clockwise);
    }
    public void TickOverlay(float elapsed)
    {
        var lightsShown = Lights != null && elapsed >= 22 && elapsed < 32;
        LightElapsed = lightsShown ? elapsed - 22 : -1;
        CurrentPulse = lightsShown ? Lights!.Wave(Math.Clamp((int)(LightElapsed / 2), 0, 5)) : [];
        var wave = Array.FindLastIndex(WaveTimes, time => elapsed >= time);
        CurrentExplosion = Lights != null && wave >= 0 && elapsed - WaveTimes[wave] <= ExplosionShownSeconds ? Lights.Wave(wave) : [];
    }
    private sealed class ResolveEffect(Action<EnemyActionContext> effect) : IEnemyActionEffect
    { public void Apply(EnemyActionContext context, System.Collections.Generic.IReadOnlyList<SimCharacter> hits) => effect(context); }
    private void Cleanup()
    {
        world.PracticeInvulnerability.Clear();
        foreach (var actor in actors) actor.Despawn(); actors.Clear();
        foreach (var member in world.Party.ActiveMembers()) member.RemoveStatus(2461);
        CurrentPulse = []; CurrentExplosion = []; LightElapsed = -1;
    }
}
