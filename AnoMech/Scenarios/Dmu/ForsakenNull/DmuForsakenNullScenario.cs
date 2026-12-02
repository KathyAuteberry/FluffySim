using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Dmu.ForsakenNull;

// Dancing Mad P5's last mechanic: Forsaken, four rounds of black holes the party dodges as one stack,
// then Forsaken Null, the enrage. The run ends as Forsaken Null's cast bar fills; the boss-HP race is
// not simulated. Timed to the 2026-11-29 retail clear.
public sealed class DmuForsakenNullScenario : IScenario
{
    public string Name => "Forsaken Null";
    public IPhase Phase => DmuZone.P5;
    public bool SupportsSolo => true;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new DmuForsakenNullAi()];

    public const float CastAt = 2f;
    public static readonly float[] RoundStarts = [A(9.96f), A(18.13f), A(26.27f), A(34.43f)];
    private const float GroundsAfterStart = 0.09f;
    private const float MarkerAfterStart = 2.0f;
    public const float BondsAfterStart = 5.09f;
    private const float PoolsAfterStart = 5.63f;
    public static readonly float NullAt = A(44.57f);
    private const float NullCastSeconds = 25.7f;
    private const float NullMarkersAfterCast = 0.8f;
    // A player caught 7.0 y from a black hole's centre; the party held 9.2 y out unharmed.
    public const float PoolRadius = 7f;
    private const float PoolKillsAfter = 2.19f;
    private const float LatticeStep = DmuForsakenNullState.GridStep / 2f;

    private const uint MapEffectAppear = 0x00200010;
    private const uint MapEffectNullStart = 0x00100008;
    private const uint MapEffectNullEnd = 0x00080004;
    private const byte FirstRoundMarker = 0x1D;
    private const byte NullMarker = 0x21;
    private const uint StackLockon = 161;
    private const ushort ForsakenStatus = 0x1418;

    public SimEnemy? SharedKefka { get; init; }

    private SimWorld world = null!;
    private readonly List<int> pools = [];
    private readonly HashSet<SimCharacter> caught = [];
    private SimEnemy? poolHelper;

    private static float A(float sinceForsaken) => CastAt + sinceForsaken;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        pools.Clear();
        caught.Clear();
        var state = new DmuForsakenNullState(world.Rng);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DmuForsakenNullState>)AiStrats[idx]).Run(state, world);

        var party = world.Party;
        var kefka = SharedKefka ?? world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, MathF.PI)));
        SimEnemy?[] helpers = [DmuFellForces.SpawnHelper(world), DmuFellForces.SpawnHelper(world), DmuFellForces.SpawnHelper(world), DmuFellForces.SpawnHelper(world)];
        poolHelper = DmuFellForces.SpawnHelper(world);

        world.Events.Add(CastAt, () => kefka?.Cast(DmuP5Actions.Forsaken));
        for (var round = 0; round < DmuForsakenNullState.Rounds; round++)
        {
            var r = round;
            var start = RoundStarts[r];
            var target = state.StackTargets[r];
            world.Events.Add(start, () =>
            {
                if (r > 0) kefka?.Cast(DmuP5Actions.ForsakenRaidwide);
                party.Get(target)?.AttachLockonVfx(StackLockon, BondsAfterStart);
                state.Spots[r] = party.Get(target) is { } marked ? Snap(new Vector2(marked.Position.X, marked.Position.Z)) : Vector2.Zero;
            });
            world.Events.Add(start + GroundsAfterStart, () =>
            {
                var grounds = state.Grounds[r];
                for (var i = 0; i < grounds.Count; i++)
                    CastFrom(helpers[i], DmuP5Actions.ForsakenGround, DmuForsakenNullState.Position(grounds[i]));
                CastFrom(helpers[2], DmuP5Actions.ForsakenSpot, state.Spots[r] ?? Vector2.Zero);
            });
            world.Events.Add(start + MarkerAfterStart, () => world.Map.AddEffect(MapEffectAppear, (byte)(FirstRoundMarker + r)));
            world.Events.Add(start + BondsAfterStart, () => helpers[3]?.Cast(DmuP5Actions.ForsakenBonds, party.Get(target)));
            world.Events.Add(start + PoolsAfterStart, () =>
            {
                foreach (var pool in state.Grounds[r])
                {
                    pools.Add(pool);
                    world.Map.AddEffect(MapEffectAppear, PoolMapEffect(pool));
                }
            });
        }
        world.Events.Add(NullAt, () => kefka?.Cast(DmuP5Actions.ForsakenNull));
        world.Events.Add(NullAt + NullMarkersAfterCast, () =>
        {
            world.Map.AddEffect(MapEffectNullStart, NullMarker);
            for (var r = 0; r < DmuForsakenNullState.Rounds; r++) world.Map.AddEffect(MapEffectNullEnd, (byte)(FirstRoundMarker + r));
        });
        world.Events.Add(NullAt + NullCastSeconds, () => { });
    }

    public void Tick(float delta, float elapsed)
    {
        if (pools.Count == 0) return;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && !caught.Contains(m)).ToList())
        {
            var at = new Vector2(member.Position.X, member.Position.Z);
            if (!pools.Any(pool => Vector2.Distance(at, DmuForsakenNullState.Position(pool)) < PoolRadius)) continue;
            caught.Add(member);
            poolHelper?.Cast(DmuP5Actions.BlackHoleTouch, member);
            member.AddStatus(ForsakenStatus, PoolKillsAfter);
            world.Events.Add(PoolKillsAfter, () => member.Die(DmuP5Actions.Id.BlackHoleTouch, "Walked into a black hole"));
        }
    }

    private static void CastFrom(SimEnemy? helper, Core.EnemyActions.EnemyAction action, Vector2 at)
    {
        helper?.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), 0f));
        helper?.Cast(action);
    }

    // Forsaken lands on the 6.75 y lattice point nearest its stack target.
    private static Vector2 Snap(Vector2 at) => new(MathF.Round(at.X / LatticeStep) * LatticeStep, MathF.Round(at.Y / LatticeStep) * LatticeStep);

    private static byte PoolMapEffect(int octant) => octant switch
    {
        DmuForsakenNullState.Centre => 0x14,
        2 => 0x15, 0 => 0x16, 6 => 0x17, 4 => 0x18,
        3 => 0x19, 1 => 0x1A, 7 => 0x1B, _ => 0x1C,
    };
}
