using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.LalaAnalysis;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.LalaSpatialTactics;

// Spatial Tactics through Arcane Array's fonts and the third Arcane Blight. Spatial Tactics' cast starts at 2 s.
public sealed class LalaSpatialTacticsScenario : IScenario
{
    private const int HelperCount = 12;
    public const float FirstPulse = 17.91f;
    public const float PulseStep = 1.207f;
    private const float FireAfterPulse = 0.19f;
    private const float StatusSeconds = 23f;
    public const float BlightLands = 34.35f;

    public string Name => "Spatial Tactics";
    public IPhase Phase => AloaloZone.LalaPhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new LalaSpatialTacticsAi()];
    public object SettingsOverrides => Overrides;
    public LalaSpatialTacticsStateOverrides Overrides { get; } = new();
    public LalaSpatialTacticsState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private SimWorld world = null!;
    private LalaSpatialTacticsState state = null!;
    private SimEnemy lala = null!;
    private SimEnemy? globe;
    private readonly Dictionary<(bool, int), SimEnemy> fonts = [];
    private int nextHelper;

    public static float PulseAt(int step) => FirstPulse + step * PulseStep;
    public static float FireAt(int step) => PulseAt(step) + FireAfterPulse;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new LalaSpatialTacticsState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        fonts.Clear();
        globe = null;
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<LalaSpatialTacticsState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => lala.Cast(LalaActions.SpatialTactics));
        world.Events.Add(7.91f, () =>
        {
            foreach (var role in LalaSpatialTacticsState.Seats)
                world.Party.Get(role)?.SetStatusStacks(StatusId.SubtractiveSuppressorBeta, state.Stacks[role], StatusSeconds);
        });
        world.Events.Add(9.12f, () => lala.Cast(LalaActions.ArcaneArraySpatial));
        world.Events.Add(12.87f, () =>
        {
            Arrows(0x00020001, 13, 37);
            Pulse(0);
        });
        world.Events.Add(13.10f, SpawnFontsAndGlobe);
        world.Events.Add(18.04f, () => Arrows(0x00200010, 13, 37));
        for (var step = 1; step < LalaAnalysisState.NorthPath.Length; step++)
        {
            var s = step;
            world.Events.Add(PulseAt(step), () => Pulse(s));
        }
        foreach (var (slots, at) in new[] { ((byte)14, 19.03f), (15, 20.24f), (16, 21.44f), (17, 22.65f), (22, 23.86f), (21, 25.08f), (20, 26.28f), (19, 27.49f), (18, 28.70f) })
        {
            var slot = (byte)slots;
            world.Events.Add(at, () => Arrows(0x00020001, slot, (byte)(50 - slot)));
            world.Events.Add(at + 0.22f, () => Arrows(0x00200010, slot, (byte)(50 - slot)));
        }
        foreach (var font in state.FontSteps)
        {
            var f = font;
            world.Events.Add(FireAt(f.Step), () => FireFont(f));
        }
        world.Events.Add(FireAt(state.GlobeStep.Step), () => globe?.Cast(LalaActions.RadianceToAll(ctx => ctx.Hits.ToList().ForEach(TakeStack))));
        world.Events.Add(23.28f, () => lala.Cast(LalaActions.AngularAddition(state.Blight.Multiplier)));
        world.Events.Add(28.30f, () => lala.AttachLockonVfx(state.Blight.Clockwise ? LockonId.LalaClockwise : LockonId.LalaCounterClockwise, 6f, persistent: false));
        world.Events.Add(28.39f, () =>
        {
            lala.Cast(LalaActions.ArcaneBlight(state.Blight.Side));
            Helper(Vector2.Zero, state.Blight.ConeFacing).Cast(LalaActions.ArcaneBlightCone);
        });
        world.Events.Add(29.59f, () => lala.AddStatus(state.Blight.Multiplier == 3 ? StatusId.LalaTimesThree : StatusId.LalaTimesFive));
        world.Events.Add(30.85f, PunishLeftovers);
        world.Events.Add(35f, () => DiagnosticLog.Info("[LalaSpatialTactics] End"));
    }

    private void Spawn()
    {
        lala = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Lala, BNpcNameId.Lala, Level, Appearance: Looks.Lala, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, LalaArcaneBlightState.LalaFacing)))!;
        for (var i = 0; i < HelperCount; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Lala, Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))) is { } helper)
                helpers.Add(helper);
    }

    private SimEnemy Helper(Vector2 at, float facing = 0f)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));
        return helper;
    }

    private void Arrows(uint mapState, params byte[] slots)
    {
        foreach (var slot in slots) world.Map.AddEffect(mapState, slot);
    }

    private void Pulse(int step)
    {
        foreach (var north in new[] { true, false })
            Helper(LalaAnalysisState.PathTile(north, step) - new Vector2(0f, LalaAnalysisState.TileSize / 2f)).Cast(LalaActions.BrightPulse(step == 0));
    }

    private void SpawnFontsAndGlobe()
    {
        foreach (var font in state.FontSteps)
            if (Spawn(BNpcBaseId.ArcaneFont, BNpcNameId.ArcaneFont, LalaSpatialTacticsState.TileOf(font)) is { } actor)
                fonts[font] = actor;
        globe = Spawn(BNpcBaseId.ArcaneGlobe, BNpcNameId.ArcaneGlobe, LalaSpatialTacticsState.TileOf(state.GlobeStep));
    }

    private SimEnemy? Spawn(uint baseId, uint nameId, Vector2 at) =>
        world.SpawnEnemy(new EnemySpawnConfig(baseId, nameId, Level, EnemyList: EnemyListMode.Never, Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f)));

    private void FireFont((bool NorthPath, int Step) font)
    {
        if (fonts.TryGetValue(font, out var actor)) actor.Cast(LalaActions.InfernoDivide(ctx => ctx.Hits.ToList().ForEach(TakeStack)));
    }

    private void TakeStack(SimCharacter member)
    {
        if (!member.IsAlive()) return;
        if (member.HasStatus(StatusId.SubtractiveSuppressorBeta)) member.RemoveStatus(StatusId.SubtractiveSuppressorBeta, stacks: 1);
        else Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.MassiveExplosion with { Area = new() { AdjustTargets = Targets.Custom((_, _) => [member]) } }, member);
    }

    private void PunishLeftovers()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && m.HasStatus(StatusId.SubtractiveSuppressorBeta)).ToList())
        {
            member.RemoveStatus(StatusId.SubtractiveSuppressorBeta);
            Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.LeftoverExplosion, member);
        }
    }
}
