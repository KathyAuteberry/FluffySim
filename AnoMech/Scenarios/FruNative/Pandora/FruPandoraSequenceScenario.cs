using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.FulgentBlade;
using AnoMech.Scenarios.FruNative.ParadiseRegained;
using Dalamud.Bindings.ImGui;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using Constants = AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.FruNative.Pandora;

public sealed class FruPandoraSequenceScenario : IScenario
{
    public bool SupportsMultiplayer => true;
    public string Name => "Full Phase";
    public IPhase Phase => FruZone.P5;
    public float BgmSecondsAtStart => 15.52f;
    public IReadOnlyList<IScenarioAi> AiStrats => [new FruPandoraSequenceAi(), new FruPandoraSequenceElementalAi()];
    public object SettingsOverrides => Overrides;
    public FruPandoraSequenceOverrides Overrides { get; } = new();
    public const float EnrageCastAt = 246.32f;
    public const float EnrageHitAt = 267.82f;
    private const uint RyneAndGaiaNameId = 0x3583;

    // Fulgent Blade swings for itself while its strips roll.
    private static readonly float[] SwingsBetweenStages = [37.5f, 62.25f, 65.4f, 90.05f, 93.2f, 150.55f, 153.65f, 201.85f, 241f, 244.1f];

    private readonly SimEnemy?[] tankHelpers = new SimEnemy?[2];
    private SimWorld world = null!;
    private SimEnemy? pandora;
    private IScenario? stage;
    private float stageStarted;
    private HashSet<ISimObject> retained = [];

    private static readonly EnemyAction Enrage = new(40328)
    {
        Effects = [Resolve(ctx =>
        {
            foreach (var member in ctx.Hits) ctx.Kill(member, "Paradise Lost enrage");
        })],
        Timing = new() { ImpactDelay = 0.3f },
    };

    public void DrawSettings()
    {
        var invulnerability = Overrides.RequireInvulnerability;
        if (ImGui.Checkbox("Require invulnerability (tank practice)", ref invulnerability)) Overrides.RequireInvulnerability = invulnerability;
        var resolve = Overrides.ResolveTerminalEnrage;
        if (ImGui.Checkbox("Resolve terminal enrage", ref resolve)) Overrides.ResolveTerminalEnrage = resolve;
        ImGui.TextWrapped("Practice ends before the lethal strike unless enabled. Boss HP and the final DPS race are not simulated.");
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        stage = null;
        retained.Clear();
        world.Events.Add(0f, () =>
        {
            pandora = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: Constants.BNpcBaseId.Pandora, NameId: Constants.BNpcNameId.Pandora,
                Level: 100, Targetable: true, EnemyList: EnemyListMode.Always,
                Placement: new Placement(Vector3.Zero, MathF.PI), LayoutId: Constants.LayoutId.PandoraP5));
            for (var i = 0; i < tankHelpers.Length; i++) tankHelpers[i] = SpawnHelper();
            Begin(new FruFulgentBladeScenario { SharedPandora = pandora }, selectedAi);
        });
        foreach (var at in SwingsBetweenStages)
        {
            world.Events.Add(at, () => FruFulgentBladeScenario.SwingAtTanks(pandora));
            world.Events.Add(at + 0.7f, () => FruFulgentBladeScenario.AutoAttackTanks(world, pandora, tankHelpers));
        }
        world.Events.Add(37.35f, () => Begin(Paradise(), selectedAi));
        world.Events.Add(38.62f, () => PandoraSays(0x23));
        world.Events.Add(95.35f, () => Begin(new FruPandorasBoxScenario { SharedPandora = pandora }, selectedAi));
        world.Events.Add(113.03f, () => Begin(new FruFulgentBladeScenario { SharedPandora = pandora }, selectedAi));
        world.Events.Add(129.88f, () => FruBattleTalk.Say(world, 0x2B, Constants.RyneBattleTalk));
        world.Events.Add(134.92f, () => FruBattleTalk.Say(world, 0x2C, Constants.GaiaBattleTalk));
        world.Events.Add(141.92f, () => PandoraSays(0x25));
        world.Events.Add(154.46f, () => Begin(Paradise(second: true), selectedAi));
        world.Events.Add(203.55f, () => Begin(new FruFulgentBladeScenario { SharedPandora = pandora }, selectedAi));
        world.Events.Add(229.86f, () => FruBattleTalk.Say(world, 0x2D, Constants.GaiaBattleTalk));
        world.Events.Add(234.9f, () => FruBattleTalk.Say(world, 0x2E, Constants.RyneBattleTalk));
        world.Events.Add(239.89f, () => PandoraSays(0x2F));
        world.Events.Add(EnrageCastAt, BeginEnrage);
        world.Events.Add(246.35f, () => PandoraSays(0x30));
    }

    public void Tick(float delta, float elapsed) => stage?.Tick(delta, elapsed - stageStarted);

    private void PandoraSays(uint line) => FruBattleTalk.Say(world, line, Constants.BNpcNameId.Pandora, pandora);

    private FruParadiseRegainedScenario Paradise(bool second = false)
    {
        var scenario = new FruParadiseRegainedScenario { SharedPandora = pandora, PolarizingOffset = second ? -5.35f : 0f, Silent = second };
        ((FruParadiseRegainedStateOverrides)scenario.SettingsOverrides).RequireInvulnerability = Overrides.RequireInvulnerability;
        return scenario;
    }

    private void Begin(IScenario next, int? selectedAi)
    {
        ClearStage();
        pandora?.KeepFacing(null);
        pandora?.SetPosition(new Placement(Vector3.Zero, MathF.PI));
        pandora?.SetModelState(0);
        retained = world.Children.ToHashSet();
        stage = next;
        stageStarted = world.Events.Elapsed;
        next.Run(world, selectedAi);
    }

    private void ClearStage()
    {
        if (stage is null) return;
        var children = world.Children.Where(child => !retained.Contains(child) && !ReferenceEquals(child, pandora)).ToArray();
        void Despawn()
        {
            foreach (var child in children) child.Despawn();
        }
        // Fulgent's remaining strips keep rolling after the first Paradise cast begins.
        var remaining = stage is FruFulgentBladeScenario
            ? stageStarted + FruFulgentBladeScenario.ExalinesCompleteAt - world.Events.Elapsed
            : 0f;
        if (remaining > 0f) world.Events.Add(remaining, Despawn);
        else Despawn();
        stage = null;
    }

    private void BeginEnrage()
    {
        ClearStage();
        pandora?.KeepFacing(null);
        pandora?.Cast(40327, animationLock: 9.5f);
        if (!Overrides.ResolveTerminalEnrage) return;
        SpawnHelper()?.Cast(Enrage);
        world.Events.Add(5.44f, () => FruBattleTalk.Say(world, 0x31, Constants.GaiaBattleTalk));
        world.Events.Add(10.47f, () => FruBattleTalk.Say(world, 0x32, Constants.RyneBattleTalk));
        world.Events.Add(17.5f, () => FruBattleTalk.Say(world, 0x33, RyneAndGaiaNameId));
    }

    private SimEnemy? SpawnHelper() => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: AnoMech.Scenarios.FruNative.FruConstants.BNpcBaseId.Helper, NameId: Constants.BNpcNameId.Pandora,
        Level: 1, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(Vector3.Zero, 0f)));
}

public sealed class FruPandoraSequenceOverrides
{
    public bool ResolveTerminalEnrage { get; set; }
    public bool RequireInvulnerability { get; set; }
}
