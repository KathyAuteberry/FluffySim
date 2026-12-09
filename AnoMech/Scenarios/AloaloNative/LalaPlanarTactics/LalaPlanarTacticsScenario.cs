using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.LalaPlanarTactics;

// Planar Tactics through Symmetric Surge and Inferno Theorem. Planar Tactics' cast starts at 2 s.
public sealed class LalaPlanarTacticsScenario : IScenario
{
    private const int HelperCount = 12;
    public const float MinesArm = 22.13f;
    public const float MarchStarts = 23.90f;
    public const float MarchLength = 24f;
    private const float MarchSeconds = 6f;
    private const float CombustionAfterEntry = 0.45f;
    private const float StatusSeconds = 22f;
    public const float SurgeResolves = 29.85f;

    public string Name => "Planar Tactics";
    public IPhase Phase => AloaloZone.LalaPhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new LalaPlanarTacticsAi()];
    public object SettingsOverrides => Overrides;
    public LalaPlanarTacticsStateOverrides Overrides { get; } = new();
    public LalaPlanarTacticsState? LastState { get; private set; }
    public int MinesSetOff => spentMines.Count;

    private readonly List<SimEnemy> helpers = [];
    private readonly HashSet<int> spentMines = [];
    private SimWorld world = null!;
    private LalaPlanarTacticsState state = null!;
    private SimEnemy lala = null!;
    private int nextHelper;
    private bool armed;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new LalaPlanarTacticsState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        spentMines.Clear();
        nextHelper = 0;
        armed = false;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<LalaPlanarTacticsState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => lala.Cast(LalaActions.PlanarTactics));
        world.Events.Add(7.91f, HandOutStatuses);
        world.Events.Add(9.06f, () =>
        {
            lala.Cast(LalaActions.ArcaneMine);
            foreach (var mine in state.Mines)
                Helper(mine - new Vector2(0f, LalaPlanarTacticsState.TileSize / 2f)).Cast(LalaActions.ArcaneMineTile);
        });
        world.Events.Add(13.89f, () =>
        {
            foreach (var role in LalaPlanarTacticsState.Seats)
                world.Party.Get(role)?.AttachLockonVfx(state.Turns[role].Clockwise ? LockonId.PlayerClockwise : LockonId.PlayerCounterClockwise, 6f, persistent: false);
        });
        world.Events.Add(MinesArm, () => armed = true);
        world.Events.Add(MarchStarts, March);
        world.Events.Add(24.90f, () =>
        {
            foreach (var role in state.SurgeTargets) world.Party.Get(role)?.AttachLockonVfx(LockonId.PairStack, 5f, persistent: false);
        });
        world.Events.Add(29.29f, () => lala.Cast(LalaActions.InfernoTheorem));
        world.Events.Add(SurgeResolves, ResolveSurgeAndLeftovers);
        world.Events.Add(35f, () => DiagnosticLog.Info("[LalaPlanarTactics] End"));
    }

    public void Tick(float delta, float elapsed)
    {
        if (!armed) return;
        for (var i = 0; i < state.Mines.Count; i++)
        {
            if (spentMines.Contains(i)) continue;
            var mine = state.Mines[i];
            var stepper = world.Party.ActiveMembers().FirstOrDefault(m => m.IsAlive() && LalaPlanarTacticsState.OnTile(new Vector2(m.Position.X, m.Position.Z), mine));
            if (stepper is null) continue;
            spentMines.Add(i);
            world.Events.Add(CombustionAfterEntry, () => SetOff(stepper, mine));
        }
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

    private void HandOutStatuses()
    {
        foreach (var role in LalaPlanarTacticsState.Seats)
        {
            if (world.Party.Get(role) is not { } member) continue;
            member.AddStatus(StatusId.ForwardMarch, 16f);
            member.AddStatus(state.Turns[role].Multiplier == 3 ? StatusId.TimesThree : StatusId.TimesFive);
            member.SetStatusStacks(StatusId.SubtractiveSuppressorAlpha, state.Stacks[role], StatusSeconds);
            if (state.SurgeTargets.Contains(role)) member.AddStatus(StatusId.SurgeVector, StatusSeconds);
        }
    }

    private void March()
    {
        foreach (var role in LalaPlanarTacticsState.Seats)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            member.RemoveStatus(StatusId.ForwardMarch);
            member.RemoveStatus(StatusId.TimesThree);
            member.RemoveStatus(StatusId.TimesFive);
            var heading = member.Rotation + state.MarchQuarters(role) * MathF.PI / 2f;
            member.SetRotation(heading);
            member.AddStatus(StatusId.ForcedMarch, MarchSeconds);
            member.MarchTo(member.Position + new Vector3(MathF.Sin(heading), 0f, MathF.Cos(heading)) * MarchLength, MarchLength / MarchSeconds);
        }
    }

    private void SetOff(SimCharacter member, Vector2 mine)
    {
        if (!member.IsAlive()) return;
        if (member.HasStatus(StatusId.SubtractiveSuppressorAlpha))
        {
            member.RemoveStatus(StatusId.SubtractiveSuppressorAlpha, stacks: 1);
            Helper(mine).Cast(LalaActions.ArcaneCombustion, member);
        }
        else Helper(mine).Cast(LalaActions.MassiveExplosion with { Area = new() { AdjustTargets = Core.EnemyActions.Targets.Custom((_, _) => [member]) } }, member);
    }

    private void ResolveSurgeAndLeftovers()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            if (member.HasStatus(StatusId.SubtractiveSuppressorAlpha))
            {
                member.RemoveStatus(StatusId.SubtractiveSuppressorAlpha);
                Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.LeftoverExplosion, member);
            }
        }
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(StatusId.SurgeVector)).ToList())
        {
            member.RemoveStatus(StatusId.SurgeVector);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(LalaActions.SymmetricSurgePair, member);
        }
    }
}
