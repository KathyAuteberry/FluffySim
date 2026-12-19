using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetScenario : IScenario
{
    public const float DragonsAppearAt = CastAt + 0.2f;
    public const float FirstIconAt = CastAt + 12.30f;
    public const float IconEvery = 2f;
    public const float LunarDiveAt = CastAt + 12.43f;
    public static readonly float[] DragonDivesAt = [CastAt + 19.47f, CastAt + 21.56f, CastAt + 23.58f, CastAt + 25.62f, CastAt + 27.63f];
    public const float DiveSeconds = 3.97f;
    public const float MegaflareIconAt = CastAt + 29.29f;
    public const float MegaflareDiveAt = CastAt + 29.58f;
    public const float TowersAt = CastAt + 35.37f;
    public const float StackIconsAt = CastAt + 36.31f;
    public const float TwintaniaIconAt = CastAt + 38.29f;
    public const float TwistingDiveAt = CastAt + 38.48f;
    public const float StackHitsAt = CastAt + 41.44f;
    public const float BahamutReturnsAt = CastAt + 47.70f;
    public const float RimRadius = 24f;
    public const float TowerRadius = 11f;

    public string Name => "Grand Octet";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobGrandOctetAi(tankLimitBreak: true), new UcobGrandOctetAi(tankLimitBreak: false)];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobGrandOctetSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void RunInstanceEvents(SimWorld world) => world.Party.LimitBreak.Set(3f);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobGrandOctetState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.GrandOctet, bahamut, 12);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobGrandOctetState>)AiStrats[idx]).Run(state, world);

        var dragons = state.Dragons.Select(d => UcobNativeSpawn.Dragon(world, d.Dragon, AtRim(d.Bearing))).ToArray();
        world.Events.Add(DragonsAppearAt, () =>
        {
            foreach (var dragon in dragons) dragon?.ActorControl.PopIn();
        });
        run.AppearAt(BossesAppearAt, run.Bahamut, () => AtRim(state.BahamutBearing));
        run.AppearAt(BossesAppearAt, run.Nael, () => AtRim(state.NaelBearing));
        run.AppearAt(BossesAppearAt, run.Twintania, () => AtRim(state.TwintaniaBearing));
        run.Icons(FirstIconAt, [state.NaelBait], LockonId.LunarDive);
        run.Dive(LunarDiveAt, run.Nael, Actions.LunarDive, () => run.Living(state.NaelBait));
        for (var i = 0; i < dragons.Length; i++) DragonDive(i);
        run.Icons(MegaflareIconAt, [state.BahamutBait], LockonId.MegaflareDive);
        run.Dive(MegaflareDiveAt, run.Bahamut, Actions.MegaflareDive, () => run.Living(state.BahamutBait));
        run.Towers(TowersAt, () => state.Towers.Select(b => UcobNativeSpawn.Polar(b, TowerRadius)).ToArray());
        run.Icons(StackIconsAt, state.Stack, LockonId.MegaflareStack);
        run.Icons(TwintaniaIconAt, [state.TwintaniaBait], LockonId.TwistingDive);
        run.Dive(TwistingDiveAt, run.Twintania, Actions.TwistingDive, () => run.Living(state.TwintaniaBait));
        run.MegaflareStack(StackHitsAt, state.StackTarget, 4);
        run.Hazards.Twisters(TwistingDiveAt + DiveSeconds + TwisterAfterDive, state.Twisters);
        run.AppearAt(BahamutReturnsAt, run.Bahamut, () => AtRim(0));
        world.Events.Add(BahamutReturnsAt + 2f, () => { });

        void DragonDive(int index)
        {
            run.Icons(FirstIconAt + IconEvery * index, [state.Baits[1 + index]], LockonId.Cauterize);
            world.Events.Add(DragonDivesAt[index], () =>
            {
                if (dragons[index] is not { } dragon) return;
                if (run.Living(state.Baits[1 + index]) is { } bait) dragon.SetRotation(new Placement(dragon.Position, 0f).Face(bait.Position).Rotation);
                dragon.Cast(Actions.Cauterize(state.Dragons[index].Dragon));
            });
            world.Events.Add(DragonDivesAt[index] + DiveSeconds + 0.6f, () => dragons[index]?.FadeOut());
        }
    }

    private static Placement AtRim(int bearing) => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(bearing, RimRadius));

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
