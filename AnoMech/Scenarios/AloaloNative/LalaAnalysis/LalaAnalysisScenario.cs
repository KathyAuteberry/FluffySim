using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.LalaAnalysis;

// Analysis through Arcane Array, the second Arcane Blight and Targeted Light. Analysis' cast starts at 2 s.
public sealed class LalaAnalysisScenario : IScenario
{
    private const int HelperCount = 16;
    public const float FirstPulse = 15.89f;
    private const float RadianceAfterPulse = 0.18f;
    private const float DamageDownSeconds = 30f;

    public string Name => "Analysis and Targeted Light";
    public IPhase Phase => AloaloZone.LalaPhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new LalaAnalysisAi()];
    public object SettingsOverrides => Overrides;
    public LalaAnalysisStateOverrides Overrides { get; } = new();
    public LalaAnalysisState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> globes = [];
    private readonly Dictionary<PartyRole, Unseen> unseen = [];
    private SimWorld world = null!;
    private LalaAnalysisState state = null!;
    private SimEnemy lala = null!;
    private int nextHelper;

    public static float PulseAt(int step) => FirstPulse + step * LalaAnalysisState.PulseStep;
    public static float RadianceAt(int step) => PulseAt(step) + RadianceAfterPulse;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new LalaAnalysisState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        globes.Clear();
        unseen.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<LalaAnalysisState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => lala.Cast(LalaActions.Analysis));
        world.Events.Add(5.90f, () => MarkUnseen(r => state.FirstUnseen[r]));
        world.Events.Add(7.10f, () => lala.Cast(LalaActions.ArcaneArray));
        world.Events.Add(10.90f, () =>
        {
            Arrows(0x00020001, 13, 37);
            Pulse(0);
        });
        world.Events.Add(11.10f, SpawnGlobes);
        world.Events.Add(12.30f, () => lala.Cast(LalaActions.AngularAddition(state.Blight.Multiplier)));
        world.Events.Add(16.00f, () =>
        {
            Arrows(0x00200010, 13, 37);
            foreach (var role in LalaAnalysisState.Seats)
                world.Party.Get(role)?.AddStatus(state.Turns[role].Multiplier == 3 ? StatusId.TimesThree : StatusId.TimesFive);
        });
        for (var step = 1; step < LalaAnalysisState.NorthPath.Length; step++)
        {
            var at = PulseAt(step);
            var s = step;
            world.Events.Add(at, () => Pulse(s));
        }
        foreach (var (slots, at) in new[] { ((byte)14, 17.0f), (15, 18.2f), (16, 19.4f), (17, 20.6f), (22, 21.8f), (21, 23.0f), (20, 24.2f), (19, 25.4f), (18, 26.6f) })
        {
            var slot = (byte)slots;
            world.Events.Add(at, () => Arrows(0x00020001, slot, (byte)(50 - slot)));
            world.Events.Add(at + 0.2f, () => Arrows(0x00200010, slot, (byte)(50 - slot)));
        }
        for (var globe = 0; globe < 2; globe++)
        {
            var g = globe;
            world.Events.Add(RadianceAt(state.Globes[g].Step), () => Radiate(g));
        }
        world.Events.Add(17.30f, () =>
        {
            lala.AttachLockonVfx(state.Blight.Clockwise ? LockonId.LalaClockwise : LockonId.LalaCounterClockwise, 6f, persistent: false);
            lala.Cast(LalaActions.ArcaneBlight(state.Blight.Side));
            Helper(Vector2.Zero, state.Blight.ConeFacing).Cast(LalaActions.ArcaneBlightCone);
        });
        world.Events.Add(18.50f, () => lala.AddStatus(state.Blight.Multiplier == 3 ? StatusId.LalaTimesThree : StatusId.LalaTimesFive));
        world.Events.Add(20.90f, () =>
        {
            foreach (var role in LalaAnalysisState.Seats)
                world.Party.Get(role)?.AttachLockonVfx(state.Turns[role].Clockwise ? LockonId.PlayerClockwise : LockonId.PlayerCounterClockwise, 6f, persistent: false);
        });
        world.Events.Add(26.60f, () =>
        {
            lala.Cast(LalaActions.TargetedLight);
            foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
                Helper(Vector2.Zero).Cast(LalaActions.UnseenLight(LalaActionId.TargetedLightHit, ctx => JudgeTargetedLight(ctx, member)), member);
        });
        world.Events.Add(31.70f, () => MarkUnseen(r => state.SecondUnseen(r)));
        world.Events.Add(31.90f, () => Arrows(0x00080004, [.. Enumerable.Range(13, 10).Select(i => (byte)i), .. Enumerable.Range(28, 10).Select(i => (byte)i)]));
        world.Events.Add(34f, () => DiagnosticLog.Info("[LalaAnalysis] End"));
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

    private void Arrows(uint state, params byte[] slots)
    {
        foreach (var slot in slots) world.Map.AddEffect(state, slot);
    }

    private void SpawnGlobes()
    {
        for (var g = 0; g < 2; g++)
        {
            var at = state.GlobeAt(g);
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.ArcaneGlobe, BNpcNameId.ArcaneGlobe, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } globe)
                globes.Add(globe);
        }
    }

    private void MarkUnseen(System.Func<PartyRole, Unseen> side)
    {
        foreach (var role in LalaAnalysisState.Seats)
        {
            if (world.Party.Get(role) is not { } member) continue;
            foreach (var status in new[] { StatusId.FrontUnseen, StatusId.BackUnseen, StatusId.LeftUnseen, StatusId.RightUnseen }) member.RemoveStatus(status);
            unseen[role] = side(role);
            member.AddStatus(unseen[role] switch
            {
                Unseen.Front => StatusId.FrontUnseen,
                Unseen.Back => StatusId.BackUnseen,
                Unseen.Left => StatusId.LeftUnseen,
                _ => StatusId.RightUnseen,
            });
        }
    }

    // Each pulse square is cast from its tile's north edge, covering the tile.
    private void Pulse(int step)
    {
        foreach (var north in new[] { true, false })
            Helper(LalaAnalysisState.PathTile(north, step) - new Vector2(0f, LalaAnalysisState.TileSize / 2f)).Cast(LalaActions.BrightPulse(step == 0));
    }

    private void Radiate(int globe)
    {
        if (globe >= globes.Count) return;
        var source = state.GlobeAt(globe);
        globes[globe].Cast(LalaActions.UnseenLight(LalaActionId.Radiance, ctx =>
        {
            foreach (var hit in ctx.Hits) Judge(hit, source, knockBack: false);
        }));
    }

    private void JudgeTargetedLight(EnemyActionContext ctx, SimCharacter member)
    {
        if (ctx.Hits.Contains(member)) Judge(member, Vector2.Zero, knockBack: true);
    }

    private void Judge(SimCharacter member, Vector2 source, bool knockBack)
    {
        if (member is not ISimPartyMember seat || !unseen.TryGetValue(seat.Role, out var side)) return;
        var at = new Vector2(member.Position.X, member.Position.Z);
        if (LalaAnalysisState.SeesItUnseen(at, member.Rotation, side, source)) return;
        member.AddStatus(StatusId.DamageDown, DamageDownSeconds);
        if (knockBack) member.Push(new Vector3(source.X, 0f, source.Y), 8f, 0.5f);
        DiagnosticLog.Info($"[LalaAnalysis] {seat.Role} faced a light with a seen side ({side} unseen).");
    }
}
