using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.NaelDivebombs;

public sealed class UcobNaelDivebombsScenario : IScenario
{
    public const float QuoteAt = 3f;
    public static readonly float[] BaitIconsAt = [QuoteAt, QuoteAt + 4.03f, QuoteAt + 8.00f];
    // The dive is aimed where its player stands as the marker goes away.
    public const float LockAfterIcon = 5.2f;
    public static readonly float[][] HypernovasAt = [[QuoteAt + 5.23f, QuoteAt + 6.80f], [QuoteAt + 8.45f, QuoteAt + 10.02f]];
    public static readonly float[] DivesAt = [QuoteAt + 7.29f, QuoteAt + 11.32f, QuoteAt + 15.30f];
    public const float DiveHitsAfter = 3.98f;
    public const float VanishAt = QuoteAt + 11.58f;
    public const float FirstAttackAt = QuoteAt + 14.71f;
    public const float BeamAt = QuoteAt + 17.00f;
    public const float LateDalamudDiveAt = QuoteAt + 17.84f;
    private static readonly int[] BaitOfDragon = [0, 0, 1, 2, 2];
    private static readonly float[] Claws = [21.96f, 22.76f, 23.56f, 24.36f, 25.16f];

    public string Name => "Divebombs";
    public IPhase Phase => UcobNativeZone.Nael;
    public float BgmSecondsAtStart => 131.2f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobNaelDivebombsAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobNaelDivebombsSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobNaelDivebombsState state = null!;
    private UcobHazards hazards = null!;
    private SimEnemy? nael;
    private SimEnemy?[] dragons = [];
    private readonly Vector3?[] locks = new Vector3?[3];

    public void RunLeadIn(SimWorld worldParam) => nael = UcobNativeSpawn.Nael(worldParam, new Placement(Vector3.Zero, float.Pi));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobNaelDivebombsState(world.Rng, settings.Overrides);
        hazards = new UcobHazards(world, 6, meteors: true);
        hazards.AddAllNeurolinks();
        System.Array.Clear(locks);
        dragons = state.Dragons.Select(d => UcobNativeSpawn.Dragon(world, d.Dragon,
            UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(d.Bearing, 24f)))).ToArray();

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobNaelDivebombsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () =>
        {
            nael?.SetTarget(Tank, follow: false);
            nael?.KeepFacing(Tank);
        });
        world.Events.Add(0.8f, () =>
        {
            foreach (var dragon in dragons) dragon?.ActorControl.PopIn();
        });
        world.Events.Add(QuoteAt, () => nael?.Yell(BNpcNameId.Nael, state.MeteorFirst ? NpcYellId.MeteorThenDalamud : NpcYellId.DalamudThenBeam));
        for (var i = 0; i < 3; i++) Bait(i);
        for (var i = 0; i < HypernovasAt.Length; i++)
            foreach (var at in HypernovasAt[i]) Hypernova(at, state.Baits[i]);
        for (var i = 0; i < dragons.Length; i++) Dive(i);

        world.Events.Add(VanishAt, () =>
        {
            nael?.KeepFacing(null);
            nael?.SetTargetable(false);
            nael?.PlayActionTimeline(TimelineId.Vanish);
        });
        if (state.MeteorFirst)
        {
            world.Events.Add(FirstAttackAt, () =>
            {
                foreach (var target in state.Meteors.Select(hazards.Living).OfType<SimCharacter>().ToList())
                    hazards.MeteorStream(target);
            });
            DalamudDive(LateDalamudDiveAt);
        }
        else
        {
            DalamudDive(FirstAttackAt);
            world.Events.Add(BeamAt, () =>
            {
                if (hazards.Living(state.Beam) is { } target) nael?.Cast(Actions.ThermionicBeam, target);
            });
        }
        world.Events.Add(QuoteAt + 20.5f, () => nael?.SetTargetable(true));
        foreach (var at in Claws) world.Events.Add(QuoteAt + at, () => nael?.Cast(Actions.BahamutsClaw, Tank));
        world.Events.Add(QuoteAt + 27f, () => { });
    }

    public void Tick(float delta, float elapsed) => hazards?.Tick();

    private SimCharacter? Tank => hazards.Living(state.Tank);

    private void Bait(int index)
    {
        var role = state.Baits[index];
        world.Events.Add(BaitIconsAt[index], () => hazards.Living(role)?.AttachLockonVfx(LockonId.Cauterize));
        world.Events.Add(BaitIconsAt[index] + LockAfterIcon, () => locks[index] = world.Party.Get(role)?.Position);
    }

    private void Hypernova(float at, PartyRole role) => world.Events.Add(at, () =>
    {
        if (hazards.Living(role) is { } target) hazards.Hypernova(nael, target);
    });

    private void Dive(int index)
    {
        var bait = BaitOfDragon[index];
        world.Events.Add(DivesAt[bait] + 0.1f * (index % 2), () =>
        {
            if (dragons[index] is not { } dragon) return;
            if (locks[bait] is { } spot) dragon.SetRotation(new Placement(dragon.Position, 0f).Face(spot).Rotation);
            dragon.Cast(Actions.Cauterize(state.Dragons[index].Dragon));
        });
        world.Events.Add(DivesAt[bait] + DiveHitsAfter + 0.6f, () => dragons[index]?.FadeOut());
    }

    private void DalamudDive(float at) => world.Events.Add(at, () =>
    {
        if (Tank is not { } tank) return;
        nael?.SetPosition(new Placement(tank.Position, 0f).Face(Vector3.Zero));
        nael?.PlayActionTimeline(TimelineId.Appear);
        nael?.Cast(Actions.DalamudDive, tank);
    });
}
