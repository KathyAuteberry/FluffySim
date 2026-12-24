using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Heavensfall;

public sealed class UcobHeavensfallScenario : IScenario
{
    public const float HitAt = 7f;
    public const float FirstBurstAt = HitAt + 3.96f;
    public const float FirstMeteorsAt = HitAt + 5.53f;
    public const float SecondBurstAt = HitAt + 8.11f;
    public const float SecondMeteorsAt = HitAt + 8.65f;
    public const float BurstHitsAfter = 3.0f;
    public const float DalamudDiveAt = HitAt + 11.54f;
    public static readonly float[] Claws = [HitAt + 13.68f, HitAt + 14.48f, HitAt + 15.28f, HitAt + 16.09f, HitAt + 16.89f];

    public string Name => "Heavensfall";
    public IPhase Phase => UcobNativeZone.Heavensfall;
    public ushort? Bgm => UcobNativeZone.Twintania.Bgm;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobHeavensfallAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobHeavensfallSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobHeavensfallState state = null!;
    private UcobHazards hazards = null!;
    private SimEnemy? twintania;
    private SimEnemy? nael;

    public void RunInstanceEvents(SimWorld world) => world.Events.Add(HitAt - 3.1f, () => world.SwitchBgm(UcobNativeZone.Heavensfall.Bgm));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobHeavensfallState(world.Rng, settings.Overrides);
        hazards = new UcobHazards(world, 18, meteors: true);
        hazards.AddAllNeurolinks();
        twintania = UcobNativeSpawn.Twintania(world, new Placement(new Vector3(0.12f, 0f, 10.99f), 0f));
        twintania?.SetTargetable(false);
        nael = UcobNativeSpawn.Nael(world, new Placement(Vector3.Zero, 0f), visible: false);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobHeavensfallState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(HitAt - 4.19f, () => twintania?.PlayActionTimeline(TimelineId.TwintaniaVanish));
        UcobNativeZone.Instance.DropHeavensfallPillar(world, HitAt);
        hazards.Pillar(HitAt);
        world.Events.Add(HitAt - 2.5f, () => twintania?.Despawn());
        world.Events.Add(HitAt, () => hazards.HelperAt(Vector3.Zero)?.Cast(Actions.Heavensfall));
        Burst(FirstBurstAt, state.FirstBurstOnTheCardinals ? 0f : 22.5f);
        Meteors(FirstMeteorsAt, state.FirstMeteors);
        Burst(SecondBurstAt, state.SecondBurstOnTheCardinals ? 0f : 22.5f);
        Meteors(SecondMeteorsAt, state.SecondMeteors);
        world.Events.Add(DalamudDiveAt - 0.09f, () =>
        {
            if (hazards.Living(state.Tank) is { } tank) nael?.SetPosition(new Placement(tank.Position, 0f).Face(Vector3.Zero));
        });
        world.Events.Add(DalamudDiveAt, () =>
        {
            nael?.PlayActionTimeline(TimelineId.Appear);
            nael?.Cast(Actions.DalamudDive, hazards.Living(state.Tank));
        });
        world.Events.Add(HitAt + 13.55f, () =>
        {
            nael?.SetTargetable(true);
            nael?.SetTarget(hazards.Living(state.Tank), follow: false);
            nael?.KeepFacing(hazards.Living(state.Tank));
        });
        foreach (var at in Claws) world.Events.Add(at, () => nael?.Cast(Actions.BahamutsClaw, hazards.Living(state.Tank)));
        world.Events.Add(HitAt + 19f, () => { });
    }

    public void Tick(float delta, float elapsed) => hazards?.Tick();

    private void Burst(float at, float offset) => world.Events.Add(at, () =>
    {
        for (var i = 0; i < 8; i++)
            hazards.HelperAt(Vector3.Zero, UcobNativeSpawn.RotationFor(offset + 45f * i))?.Cast(Actions.ThermionicBurst);
    });

    private void Meteors(float at, IReadOnlyList<PartyRole> targets) => world.Events.Add(at, () =>
    {
        foreach (var target in targets.Select(hazards.Living).OfType<SimCharacter>().ToList())
            hazards.MeteorStream(target);
    });
}
