using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.HeavensfallTrio;

public sealed class UcobHeavensfallTrioScenario : IScenario
{
    public const float DivesAt = CastAt + 8.40f;
    public const float DivesHitAt = DivesAt + 3.98f;
    public const float TowersAt = CastAt + 14.38f;
    public const float PuddlesAt = CastAt + 15.37f;
    public const float HeavensfallHitsAt = CastAt + 19.95f;
    public const float FirstBurstAt = CastAt + 23.98f;
    public const float SecondBurstAt = CastAt + 25.99f;
    public const float BurstEvery = 0.535f;
    public const float BurstCastSeconds = 3f;
    public static readonly float[] HypernovasAt = [CastAt + 25.55f, CastAt + 27.12f, CastAt + 28.68f];
    public const float FireballHitsAt = CastAt + 34.8f;
    public const float TowerRadius = 22f;
    private const int BurstCount = 8;

    public string Name => "Heavensfall Trio";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public float BgmSecondsAtStart => 175.3f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobHeavensfallTrioAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobHeavensfallTrioSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobHeavensfallTrioState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.HeavensfallTrio, bahamut, 26);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobHeavensfallTrioState>)AiStrats[idx]).Run(state, world);

        Appear(run.Nael, UcobBoss.Nael);
        Appear(run.Bahamut, UcobBoss.Bahamut);
        Appear(run.Twintania, UcobBoss.Twintania);
        run.Icons(CastAt + 8.26f, [state.MegaflareDive], LockonId.MegaflareDive);
        run.Icons(CastAt + 8.26f, [state.TwistingDive], LockonId.TwistingDive);
        run.Dive(DivesAt, run.Bahamut, Actions.MegaflareDive, () => run.Living(state.MegaflareDive));
        run.Dive(DivesAt, run.Twintania, Actions.TwistingDive, () => run.Living(state.TwistingDive));
        run.Hazards.Twisters(DivesHitAt + TwisterAfterDive, state.Twisters);
        run.Towers(TowersAt, () => state.Towers.Select(b => UcobNativeSpawn.Polar(b, TowerRadius)).ToArray());
        world.Events.Add(CastAt + 14.88f, () => run.Nael?.Cast(Actions.HeavensfallCast));
        run.MegaflarePuddles(PuddlesAt, state.Puddles);
        UcobNativeZone.Instance.DropHeavensfallPillar(world, HeavensfallHitsAt);
        run.Hazards.Pillar(HeavensfallHitsAt);
        world.Events.Add(HeavensfallHitsAt, () => run.Hazards.HelperAt(Vector3.Zero)?.Cast(Actions.Heavensfall));
        for (var i = 0; i < BurstCount; i++) Burst(i);
        for (var i = 0; i < HypernovasAt.Length; i++) run.Hypernova(HypernovasAt[i], state.Hypernovas[i], run.Nael);
        run.VanishesAt(CastAt + 30.5f, run.Nael);
        SimCharacter? fireball = null;
        world.Events.Add(CastAt + 29.7f, () =>
        {
            fireball = run.Living(state.Fireball);
            fireball?.AttachLockonVfx(LockonId.Fireball);
        });
        run.BahamutReturns(CastAt + 32.5f, CastAt + 33.67f);
        run.Gigaflare(CastAt + 33.76f);
        world.Events.Add(FireballHitsAt, () =>
        {
            if (fireball is { } target && target.IsAlive()) run.Hazards.HelperAt(target.Position)?.Cast(Actions.TwintaniaFireball, target);
        });
        world.Events.Add(CastAt + 41.5f, () => { });

        void Appear(SimEnemy? boss, UcobBoss which)
            => run.AppearAt(BossesAppearAt, boss, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.Bearing(which), 24f)));

        void Burst(int index) => world.Events.Add(index == 0 ? FirstBurstAt : SecondBurstAt + BurstEvery * (index - 1), () =>
        {
            var bearing = state.FirstBurst + state.BurstDirection * 22.5f * index;
            run.Hazards.HelperAt(Vector3.Zero, UcobNativeSpawn.RotationFor(bearing))?.Cast(Actions.ThermionicBurst);
            run.Hazards.HelperAt(Vector3.Zero, UcobNativeSpawn.RotationFor(bearing + 180f))?.Cast(Actions.ThermionicBurst);
        });
    }

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
