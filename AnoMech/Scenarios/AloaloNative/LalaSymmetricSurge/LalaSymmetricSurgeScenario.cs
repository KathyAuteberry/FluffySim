using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.LalaSymmetricSurge;

// Symmetric Surge through Constructive Figure, Arcane Plot, Arcane Point and Explosive and Telluric Theorem.
// Symmetric Surge's cast starts at 2 s.
public sealed class LalaSymmetricSurgeScenario : IScenario
{
    private const int HelperCount = 16;
    public const float FirstPulse = 23.02f;
    public const float PulseStep = 1.2f;
    public const float PowerfulLightAt = 32.20f;
    public const float ExplosiveLands = 40.54f;
    public const float SurgeResolves = 44.97f;
    private const float SurgeSeconds = 37f;

    public string Name => "Symmetric Surge and Arcane Plot";
    public IPhase Phase => AloaloZone.LalaPhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new LalaSymmetricSurgeAi()];
    public object SettingsOverrides => Overrides;
    public LalaSymmetricSurgeStateOverrides Overrides { get; } = new();
    public LalaSymmetricSurgeState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> golems = [];
    private readonly HashSet<Vector2> lit = [];
    private readonly List<Vector2> puddles = [];
    private SimWorld world = null!;
    private LalaSymmetricSurgeState state = null!;
    private SimEnemy lala = null!;
    private int nextHelper;

    public static float PulseAt(int step) => FirstPulse + step * PulseStep;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new LalaSymmetricSurgeState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        golems.Clear();
        lit.Clear();
        puddles.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<LalaSymmetricSurgeState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => lala.Cast(LalaActions.SymmetricSurge));
        world.Events.Add(7.91f, () =>
        {
            foreach (var role in state.SurgeTargets) world.Party.Get(role)?.AddStatus(StatusId.SurgeVector, SurgeSeconds);
        });
        world.Events.Add(9.11f, () => lala.Cast(LalaActions.ConstructiveFigure));
        world.Events.Add(12.99f, SpawnGolems);
        world.Events.Add(14.24f, () => lala.Cast(LalaActions.ArcanePlot));
        world.Events.Add(17.98f, () =>
        {
            golems.ForEach(g => g.Cast(LalaActions.AeroII));
            Arrows(0x00020001, state.PlotStep(0));
            Pulse(0);
        });
        world.Events.Add(PulseAt(0) + 0.13f, () => Light(state.PlotStep(0)));
        for (var step = 1; step < state.StepCount; step++)
        {
            var s = step;
            world.Events.Add(PulseAt(step) - 0.09f, () => Arrows(0x00020001, state.PlotStep(s)));
            world.Events.Add(PulseAt(step), () => Pulse(s));
            world.Events.Add(PulseAt(step) + 0.13f, () => Light(state.PlotStep(s)));
        }
        world.Events.Add(26.31f, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) member.AttachLockonVfx(LockonId.ArcanePoint, 6f, persistent: false);
        });
        world.Events.Add(26.41f, () => lala.Cast(LalaActions.ArcanePoint));
        world.Events.Add(PowerfulLightAt, ShinePowerfulLights);
        world.Events.Add(35.54f, CastExplosiveTheorem);
        world.Events.Add(39.89f, () =>
        {
            foreach (var role in state.SurgeTargets) world.Party.Get(role)?.AttachLockonVfx(LockonId.PairStack, 5f, persistent: false);
        });
        world.Events.Add(ExplosiveLands, BurnTheLitSquares);
        world.Events.Add(ExplosiveLands + 0.05f, () => puddles.AddRange(world.Party.ActiveMembers().Where(m => m.IsAlive()).Select(m => new Vector2(m.Position.X, m.Position.Z))));
        world.Events.Add(41.14f, () => puddles.ForEach(p => Helper(p).Cast(LalaActions.TelluricTheorem)));
        world.Events.Add(SurgeResolves, ResolveSurge);
        world.Events.Add(47.37f, () => Arrows(0x00080004, lit));
        world.Events.Add(48f, () => DiagnosticLog.Info("[LalaSymmetricSurge] End"));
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

    private void SpawnGolems()
    {
        foreach (var (at, facing) in state.Golems)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.AloaloGolem, BNpcNameId.AloaloGolem, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), facing))) is { } golem)
                golems.Add(golem);
    }

    private void Arrows(uint mapState, IEnumerable<Vector2> squares)
    {
        foreach (var square in squares.ToList()) world.Map.AddEffect(mapState, LalaSymmetricSurgeState.Slot(square));
    }

    private void Light(IEnumerable<Vector2> squares)
    {
        var list = squares.ToList();
        Arrows(0x00200010, list);
        lit.UnionWith(list);
    }

    private void Pulse(int step)
    {
        foreach (var square in state.PlotStep(step))
            Helper(square - new Vector2(0f, LalaSymmetricSurgeState.TileSize / 2f)).Cast(LalaActions.BrightPulse(step == 0));
    }

    private List<SimCharacter> On(Vector2 square) => [.. world.Party.ActiveMembers().Where(m => m.IsAlive()
        && LalaSymmetricSurgeState.SquareOf(new Vector2(m.Position.X, m.Position.Z)) == square).Cast<SimCharacter>()];

    private void ShinePowerfulLights()
    {
        var squares = world.Party.ActiveMembers().Where(m => m.IsAlive())
            .Select(m => LalaSymmetricSurgeState.SquareOf(new Vector2(m.Position.X, m.Position.Z))).Distinct().ToList();
        foreach (var square in squares)
        {
            var sq = square;
            Helper(sq).Cast(LalaActions.PowerfulLight(() => On(sq)));
        }
        world.Events.Add(0.14f, () => Light(squares));
    }

    private void CastExplosiveTheorem()
    {
        lala.Cast(LalaActions.ExplosiveTheorem);
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            member.AttachLockonVfx(LockonId.ExplosiveTheorem, 5f, persistent: false);
            Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.ExplosiveTheoremHit, member);
        }
    }

    private void BurnTheLitSquares()
    {
        foreach (var square in lit.ToList())
            if (On(square) is { Count: > 0 } burnt)
                Helper(square).Cast(LalaActions.LitSquare(() => burnt));
    }

    private void ResolveSurge()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(StatusId.SurgeVector)).ToList())
        {
            member.RemoveStatus(StatusId.SurgeVector);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.SymmetricSurgePair, member);
        }
    }
}
