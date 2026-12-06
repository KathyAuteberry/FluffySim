using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.StaticeDartboard;

// The second Trick Reload: Dartboard of Dancing Explosives, Surprise Balloon and Beguiling Glitter.
// Trick Reload's cast starts at 2 s.
public sealed class StaticeDartboardScenario : IScenario
{
    private const int HelperCount = 12;
    public const float FirstLoad = 8.06f;
    public const float BombsSpawn = 20.38f;
    public const float FirstDanceRound = 25.83f;
    public const float DanceStep = 1.1f;
    public const float BurstsLand = 40.32f;
    public const float FirstTrapshootingLands = 42.60f;
    public const float UncommonGroundAt = 43.68f;
    public const float GlitterStatuses = 63.76f;
    public const float FirstPopLands = 69.08f;
    public const float ConesLand = 71.41f;
    public const float SecondPopLands = 73.88f;
    public const float MarchStarts = 79.74f;
    public const float MarchLength = 12f;
    private const float MarchSeconds = 2f;
    public const float SecondTrapshootingLands = 82.74f;
    private const float BombChord = 17.63f;

    public string Name => "Dartboard and Surprise Balloon";
    public IPhase Phase => AloaloZone.StaticePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new StaticeDartboardAi()];
    public object SettingsOverrides => Overrides;
    public StaticeDartboardStateOverrides Overrides { get; } = new();
    public StaticeDartboardState? LastState { get; private set; }

    private static readonly (Vector2 At, float Facing)[] NeedlesWestToEast =
        [(new(-16.2f, -11.8f), 1.15f), (new(-6.2f, -19f), 0.31f), (new(6.2f, -19f), -0.31f), (new(16.2f, -11.8f), -1.15f)];

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> slices = [];
    private readonly List<SimEnemy> bombs = [];
    private readonly List<SimEnemy> needles = [];
    private SimWorld world = null!;
    private StaticeDartboardState state = null!;
    private SimEnemy statice = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new StaticeDartboardState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        slices.Clear();
        bombs.Clear();
        needles.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<StaticeDartboardState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => statice.Cast(StaticeActions.TrickReload));
        for (var load = 0; load < StaticeTrickReloadState.Loads; load++)
        {
            var misload = state.Misloads[load];
            world.Events.Add(FirstLoad + load * StaticeTrickReloadScenario.LoadStep, () => statice.Cast(StaticeActions.Load(misload)));
        }
        world.Events.Add(16.70f, () => statice.Cast(StaticeActions.RingARingOExplosions));
        world.Events.Add(BombsSpawn, SpawnBombs);
        world.Events.Add(21.80f, () => statice.Cast(StaticeActions.DartboardOfDancingExplosives));
        world.Events.Add(22.75f, () => { if (bombs.Count > state.LitBomb) bombs[state.LitBomb].SetAnimationState(0, 1); });
        world.Events.Add(25.39f, () =>
        {
            world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.DartboardSlot);
            foreach (var role in state.BullsEyes) world.Party.Get(role)?.AddStatus(StatusId.BullsEye, 18f);
        });
        for (var round = 0; round < state.DanceRounds; round++)
        {
            var r = round + 1;
            world.Events.Add(FirstDanceRound + round * DanceStep, () => Dance(r));
        }
        world.Events.Add(34.51f, () => statice.Cast(StaticeActions.Trapshooting(first: false)));
        world.Events.Add(38.85f, () =>
        {
            foreach (var bomb in state.Triangles.First(t => t.Contains(state.LitBomb))) if (bomb < bombs.Count) bombs[bomb].Cast(StaticeActions.Burst);
        });
        world.Events.Add(41.35f, () => bombs.ForEach(b => b.Despawn()));
        world.Events.Add(FirstTrapshootingLands, () => Trapshoot(state.StackFirst));
        world.Events.Add(43.59f, () => world.Map.AddEffect(0x08000001, MapEffect.DartboardSlot));
        world.Events.Add(UncommonGroundAt, JudgeTheColours);
        world.Events.Add(46.63f, () => world.Map.AddEffect(0x00080004, MapEffect.DartboardSlot));
        world.Events.Add(52.14f, () => statice.Cast(StaticeActions.SurpriseBalloon));
        world.Events.Add(56.70f, () =>
        {
            world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.WestBalloonSlot);
            world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.EastBalloonSlot);
        });
        var order = state.EastBalloonFirst ? NeedlesWestToEast : [.. NeedlesWestToEast.Reverse()];
        for (var i = 0; i < order.Length; i++)
        {
            var needle = order[i];
            world.Events.Add(57.01f + i * 1.61f, () => SpawnNeedle(needle.At, needle.Facing));
        }
        world.Events.Add(59.29f, () => statice.Cast(StaticeActions.BeguilingGlitter));
        world.Events.Add(GlitterStatuses, HandOutGlitters);
        world.Events.Add(66.36f, () =>
        {
            for (var i = 0; i < slices.Count; i++) slices[i].AttachLockonVfx(LockonId.SliceOrderFirst + (uint)i, 6f, persistent: false);
        });
        world.Events.Add(66.44f, () =>
        {
            statice.Cast(StaticeActions.TriggerHappy);
            for (var slice = 1; slice <= 6; slice++)
                Helper(Vector2.Zero, StaticeTrickReloadState.SliceFacing(slice))
                    .Cast(slice == state.SafeSlice ? StaticeActions.TriggerHappyFake : StaticeActions.TriggerHappyCone);
        });
        world.Events.Add(FirstPopLands - 2.28f, () => Helper(state.FirstBalloon).Cast(StaticeActions.Pop));
        for (var i = 0; i < 4; i++)
        {
            var n = i;
            world.Events.Add(66.80f + i * 1.6f, () => { if (n < needles.Count) needles[n].Cast(StaticeActions.SurpriseNeedle); });
        }
        world.Events.Add(69.04f, () => world.Map.AddEffect(0x00200004, state.EastBalloonFirst ? MapEffect.EastBalloonSlot : MapEffect.WestBalloonSlot));
        world.Events.Add(SecondPopLands - 2.29f, () => Helper(state.SecondBalloon).Cast(StaticeActions.Pop));
        world.Events.Add(73.84f, () => world.Map.AddEffect(0x00200004, state.EastBalloonFirst ? MapEffect.WestBalloonSlot : MapEffect.EastBalloonSlot));
        world.Events.Add(74.64f, () => statice.Cast(StaticeActions.Trapshooting(first: false)));
        world.Events.Add(MarchStarts, March);
        world.Events.Add(SecondTrapshootingLands, () => Trapshoot(!state.StackFirst));
        world.Events.Add(84f, () => DiagnosticLog.Info("[StaticeDartboard] End"));
    }

    private void Spawn()
    {
        statice = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Statice, BNpcNameId.Statice, Level, Appearance: Looks.Statice, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, float.Pi)))!;
        for (var slice = 1; slice <= 6; slice++)
        {
            var at = StaticeTrickReloadState.SliceAt(slice);
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.ConeSlice, BNpcNameId.ConeSlice, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } marker)
                slices.Add(marker);
        }
        for (var i = 0; i < HelperCount; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Statice, Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))) is { } helper)
                helpers.Add(helper);
    }

    private SimEnemy Helper(Vector2 at, float facing = 0f)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));
        return helper;
    }

    private void SpawnBombs()
    {
        foreach (var at in StaticeTrickReloadState.Bombs)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Bomb, BNpcNameId.Bomb, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } bomb)
                bombs.Add(bomb);
        if (bombs.Count < StaticeTrickReloadState.Bombs.Length) return;
        foreach (var triangle in state.Triangles)
            for (var i = 0; i < 3; i++)
                world.Tether(bombs[triangle[i]], bombs[triangle[(i + 1) % 3]], TetherId.BombsLink);
    }

    private void Dance(int rounds)
    {
        for (var bomb = 1; bomb < bombs.Count; bomb++)
        {
            var to = StaticeTrickReloadState.Bombs[StaticeDartboardState.Danced(bomb, rounds)];
            bombs[bomb].MoveTo(new Vector3(to.X, 0f, to.Y), BombChord / (DanceStep - 0.1f));
        }
    }

    private void SpawnNeedle(Vector2 at, float facing)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Needle, BNpcNameId.Needle, Level, EnemyList: EnemyListMode.Never,
                Placement: new Placement(new Vector3(at.X, 0f, at.Y), facing))) is { } needle)
            needles.Add(needle);
    }

    private void Trapshoot(bool stack)
    {
        var alive = world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList();
        if (stack)
        {
            if ((world.Party.Get(state.StackTarget) is { } target && target.IsAlive() ? target : alive.FirstOrDefault()) is { } t)
                Helper(new Vector2(t.Position.X, t.Position.Z)).Cast(StaticeActions.TrapshootingStack, t);
            return;
        }
        foreach (var member in alive) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(StaticeActions.TrapshootingSpread, member);
    }

    private void JudgeTheColours()
    {
        var bullsEyes = state.BullsEyes.Select(r => world.Party.Get(r)).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
        var colours = bullsEyes.Select(m => StaticeDartboardState.Colour(new Vector2(m.Position.X, m.Position.Z))).ToList();
        if (colours.Distinct().Count() == colours.Count) Helper(Vector2.Zero).Cast(StaticeActions.UncommonGround);
        else Helper(Vector2.Zero).Cast(StaticeActions.UncommonGroundFail(() => bullsEyes));
    }

    private void HandOutGlitters()
    {
        foreach (var role in StaticeDartboardState.Seats)
            world.Party.Get(role)?.AddStatus(state.Glitters[role] switch
            {
                Glitter.Forward => StatusId.GlitterForwardMarch,
                Glitter.About => StatusId.GlitterAboutFace,
                Glitter.Left => StatusId.GlitterLeftFace,
                _ => StatusId.GlitterRightFace,
            }, 16f);
    }

    private void March()
    {
        foreach (var role in StaticeDartboardState.Seats)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            foreach (var status in new[] { StatusId.GlitterForwardMarch, StatusId.GlitterAboutFace, StatusId.GlitterLeftFace, StatusId.GlitterRightFace })
                member.RemoveStatus(status);
            var heading = member.Rotation + StaticeDartboardState.Offset(state.Glitters[role]);
            member.SetRotation(heading);
            member.AddStatus(StatusId.GlitterForcedMarch, MarchSeconds);
            member.MarchTo(member.Position + new Vector3(MathF.Sin(heading), 0f, MathF.Cos(heading)) * MarchLength, MarchLength / MarchSeconds);
        }
    }
}
