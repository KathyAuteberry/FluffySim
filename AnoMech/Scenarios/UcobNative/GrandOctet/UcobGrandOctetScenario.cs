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

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetScenario : IScenario
{
    // UNVERIFIED: the whole timeline; no capture reaches this attack.
    public const float FirstIconAt = CastAt + 12.4f;
    public const float IconEvery = 2f;
    public const float DragonLocksAfterIcon = 5.2f;
    public const float DragonCastsAfterIcon = 7.29f;
    public const float DiveSeconds = 3.98f;
    public const float LunarDiveAt = CastAt + 12.53f;
    public const float MegaflareDiveAt = CastAt + 29.5f;
    public const float TowersAt = CastAt + 35.5f;
    public const float StackIconsAt = CastAt + 36.4f;
    public const float TwistingDiveAt = CastAt + 38.7f;
    public const float StackHitsAt = CastAt + 41.5f;
    public const float RimRadius = 24f;
    public const float TowerRadius = 12f;

    public string Name => "Grand Octet";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobGrandOctetAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobGrandOctetSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobGrandOctetState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.GrandOctet, bahamut, 12);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobGrandOctetState>)AiStrats[idx]).Run(state, world);

        var dragons = state.Dragons.Select(d => UcobNativeSpawn.Dragon(world, d.Dragon, AtRim(d.Bearing))).ToArray();
        run.AppearAt(BossesAppearAt, run.Bahamut, () => AtRim(state.BahamutBearing));
        run.AppearAt(BossesAppearAt, run.Nael, () => AtRim(state.NaelBearing));
        run.AppearAt(BossesAppearAt, run.Twintania, () => AtRim(state.TwintaniaBearing));
        world.Events.Add(BossesAppearAt, () =>
        {
            foreach (var dragon in dragons) dragon?.ActorControl.PopIn();
        });
        run.Icons(FirstIconAt, [state.NaelBait], LockonId.LunarDive);
        run.Dive(LunarDiveAt, run.Nael, Actions.LunarDive, () => run.Living(state.NaelBait));
        for (var i = 0; i < dragons.Length; i++) DragonDive(i);
        run.Icons(CastAt + 29.4f, [state.BahamutBait], LockonId.MegaflareDive);
        run.Dive(MegaflareDiveAt, run.Bahamut, Actions.MegaflareDive, () => run.Living(state.BahamutBait));
        run.Towers(TowersAt, () => state.Towers.Select(b => UcobNativeSpawn.Polar(b, TowerRadius)).ToArray());
        run.Icons(StackIconsAt, state.Stack, LockonId.MegaflareStack);
        run.Icons(TwistingDiveAt, [state.TwintaniaBait], LockonId.TwistingDive);
        run.Dive(TwistingDiveAt, run.Twintania, Actions.TwistingDive, () => run.Living(state.TwintaniaBait));
        run.MegaflareStack(StackHitsAt, state.StackTarget, 4);
        run.Hazards.Twisters(TwistingDiveAt + DiveSeconds + TwisterAfterDive, state.Twisters);
        run.BahamutReturns(CastAt + 46.5f, CastAt + 47.7f);
        world.Events.Add(CastAt + 50f, () => { });

        void DragonDive(int index)
        {
            var icon = FirstIconAt + IconEvery * index;
            Vector3? locked = null;
            run.Icons(icon, [state.Baits[1 + index]], LockonId.Cauterize);
            world.Events.Add(icon + DragonLocksAfterIcon, () => locked = world.Party.Get(state.Baits[1 + index])?.Position);
            world.Events.Add(icon + DragonCastsAfterIcon, () =>
            {
                if (dragons[index] is not { } dragon) return;
                if (locked is { } spot) dragon.SetRotation(new Placement(dragon.Position, 0f).Face(spot).Rotation);
                dragon.Cast(Actions.Cauterize(state.Dragons[index].Dragon));
            });
            world.Events.Add(icon + DragonCastsAfterIcon + DiveSeconds + 0.6f, () => dragons[index]?.FadeOut());
        }
    }

    private static Placement AtRim(int bearing) => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(bearing, RimRadius));

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
