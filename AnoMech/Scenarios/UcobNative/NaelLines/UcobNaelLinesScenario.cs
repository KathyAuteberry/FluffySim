using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.NaelLines;

// From Bahamut's Favor to the Ravensbeak after the third line.
public sealed class UcobNaelLinesScenario : IScenario
{
    public const float FavorAt = 2f;
    public static readonly float[] LightningAt = [FavorAt + 10.01f, FavorAt + 35.14f, FavorAt + 54.27f, FavorAt + 81.40f];
    public static readonly float[] LightningHitsAt = [FavorAt + 16.09f, FavorAt + 41.22f, FavorAt + 60.35f, FavorAt + 87.48f];
    public static readonly float[] TetherAt = [FavorAt + 16.94f, FavorAt + 32.10f, FavorAt + 58.25f, FavorAt + 79.39f];
    public static readonly float[] FireAt = [FavorAt + 22.03f, FavorAt + 37.19f, FavorAt + 63.35f, FavorAt + 84.49f];
    public static readonly float[][] WingsAt =
    [
        [FavorAt + 20.02f, FavorAt + 24.18f],
        [FavorAt + 48.37f, FavorAt + 52.53f, FavorAt + 56.69f],
        [FavorAt + 84.89f, FavorAt + 89.04f, FavorAt + 93.20f],
    ];
    public static readonly float[] DoomsAt = [FavorAt + 21.05f, FavorAt + 50.20f, FavorAt + 86.36f];
    public static readonly float[] DoomSeconds = [6f, 10f, 16f];
    public const float SalvationAppearsAfter = 4.0f;
    public const float FirstQuoteAt = FavorAt + 11.13f;
    public const float DynamoAt = FavorAt + 16.22f;
    public const float FirstLineEndsAt = FavorAt + 19.31f;
    public const float SecondQuoteAt = FavorAt + 39.43f;
    public const float BeamAt = FavorAt + 44.53f;
    public const float SecondLineEndsAt = FavorAt + 47.61f;
    public const float ThirdQuoteAt = FavorAt + 72.73f;
    public const float RavenDiveAt = FavorAt + 78.00f;
    public const float ThirdLineEndsAt = FavorAt + 81.09f;
    public const float RavensbeakAt = FavorAt + 102.22f;

    private static readonly float[] Iceballs = [13.01f, 15.06f, 17.12f, 19.17f, 28.29f, 30.35f, 32.41f, 34.47f, 54.59f, 56.65f,
        58.70f, 60.76f, 75.90f, 77.96f, 80.02f, 82.07f, 90.20f, 91.32f, 92.44f, 93.56f, 94.68f, 95.80f, 96.92f, 98.02f];
    private static readonly float[] Claws = [30.44f, 31.24f, 32.05f, 32.85f, 33.66f, 66.75f, 67.55f, 68.36f, 69.16f, 69.96f];

    public string Name => "Lines 1–3";
    public IPhase Phase => UcobNativeZone.Nael;
    public float BgmSecondsAtStart => 20.85f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobNaelLinesAi()];
    public bool SupportsLearnMode => true;
    public LearnSheet? LearnSheet { get; private set; }
    public IReadOnlyList<LearnNote> LearnNotes { get; private set; } = [];
    public UcobNaelLinesState? LastState { get; private set; }

    public IReadOnlyList<LearnMarker> LearnTimeline { get; } = new LearnMarker[]
    {
        new(LightningHitsAt[0], "Chain Lightning 1"),
        new(DynamoAt, "Dynamo"),
        new(FirstLineEndsAt, "Line 1 ends"),
        new(FireAt[0], "Fireball 1"),
        new(DoomsAt[0] + DoomSeconds[1], "Dooms 1"),
        new(FireAt[1], "Fireball 2"),
        new(LightningHitsAt[1], "Chain Lightning 2"),
        new(BeamAt, "Beam"),
        new(SecondLineEndsAt, "Line 2 ends"),
        new(DoomsAt[1] + DoomSeconds[2], "Dooms 2"),
        new(LightningHitsAt[2], "Chain Lightning 3"),
        new(FireAt[2], "Fireball 3"),
        new(RavenDiveAt, "Raven Dive"),
        new(ThirdLineEndsAt, "Line 3 ends"),
        new(FireAt[3], "Fireball 4"),
        new(LightningHitsAt[3], "Chain Lightning 4"),
        new(DoomsAt[2] + DoomSeconds[2], "Dooms 3"),
        new(RavensbeakAt, "Ravensbeak"),
    }.OrderBy(m => m.Time).ToList();
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobNaelLinesSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobNaelLinesState state = null!;
    private UcobHazards hazards = null!;
    private SimEnemy? nael;
    private readonly Dictionary<UcobDragon, SimEnemy?> dragons = [];

    public void RunLeadIn(SimWorld worldParam) => nael = UcobNativeSpawn.Nael(worldParam, new Placement(Vector3.Zero, float.Pi));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UcobNaelLinesState(world.Rng, settings.Overrides);
        LearnSheet = UcobNaelLinesLearnSheet.Build(state, world.Party.PlayerRole);
        LearnNotes =
        [
            UcobNaelQuotes.Note(FirstLineYell(state), FirstQuoteAt, FirstLineEndsAt),
            UcobNaelQuotes.Note(SecondLineYell(state), SecondQuoteAt, SecondLineEndsAt),
            UcobNaelQuotes.Note(ThirdLineYell(state), ThirdQuoteAt, ThirdLineEndsAt),
        ];
        hazards = new UcobHazards(world, 4);
        hazards.AddAllNeurolinks();
        dragons.Clear();

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobNaelLinesState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () =>
        {
            nael?.SetTarget(MainTank, follow: false);
            nael?.KeepFacing(MainTank);
        });
        world.Events.Add(FavorAt, () =>
        {
            nael?.Cast(Actions.BahamutsFavor);
            foreach (var (dragon, bearing) in System.Enum.GetValues<UcobDragon>().Zip(state.DragonBearings))
                dragons[dragon] = UcobNativeSpawn.Dragon(world, dragon, UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(bearing, 24f)));
        });
        world.Events.Add(FavorAt + 0.8f, () =>
        {
            foreach (var dragon in dragons.Values) dragon?.ActorControl.PopIn();
        });

        for (var i = 0; i < Iceballs.Length; i++)
        {
            var role = state.Iceballs[i % state.Iceballs.Count];
            world.Events.Add(FavorAt + Iceballs[i], () =>
            {
                if (hazards.Living(role) is { } target) dragons[UcobDragon.Iceclaw]?.Cast(Actions.Iceball, target);
            });
        }
        for (var i = 0; i < LightningAt.Length; i++) Lightning(LightningAt[i], LightningHitsAt[i], state.Lightnings[i]);
        for (var i = 0; i < FireAt.Length; i++) Fire(TetherAt[i], FireAt[i], state.Fires[i]);
        for (int set = 0, wing = 0; set < WingsAt.Length; set++)
        {
            Doom(DoomsAt[set], state.Dooms[set]);
            foreach (var at in WingsAt[set]) Wings(at, state.Wings[wing++]);
        }
        foreach (var at in Claws) world.Events.Add(FavorAt + at, () => nael?.Cast(Actions.BahamutsClaw, MainTank));

        Quote(FirstQuoteAt, FirstLineYell(state));
        Dynamo(DynamoAt);
        if (state.FirstLineChariot) Chariot(FirstLineEndsAt);
        else Beam(FirstLineEndsAt, state.Beams[0]);

        Quote(SecondQuoteAt, SecondLineYell(state));
        Beam(BeamAt, state.Beams[1]);
        if (state.SecondLineChariot) Chariot(SecondLineEndsAt);
        else Dynamo(SecondLineEndsAt);

        Quote(ThirdQuoteAt, ThirdLineYell(state));
        world.Events.Add(RavenDiveAt, RavenDive);
        if (state.ThirdLineChariot) Chariot(ThirdLineEndsAt);
        else Dynamo(ThirdLineEndsAt);
        world.Events.Add(RavensbeakAt - 6f, () => nael?.MoveTo(Vector3.Zero, 6f));
        world.Events.Add(RavensbeakAt, () => nael?.Cast(Actions.Ravensbeak, MainTank));
        world.Events.Add(RavensbeakAt + 6f, () => { });
    }

    public void Tick(float delta, float elapsed) => hazards?.Tick();

    private SimCharacter? MainTank => hazards.Living(PartyRole.MainTank);

    public static ushort FirstLineYell(UcobNaelLinesState s) => s.FirstLineChariot ? NpcYellId.DynamoThenChariot : NpcYellId.DynamoThenBeam;
    public static ushort SecondLineYell(UcobNaelLinesState s) => s.SecondLineChariot ? NpcYellId.BeamThenChariot : NpcYellId.BeamThenDynamo;
    public static ushort ThirdLineYell(UcobNaelLinesState s) => s.ThirdLineChariot ? NpcYellId.RavenThenChariot : NpcYellId.RavenThenDynamo;

    private void Quote(float at, ushort yellId) => world.Events.Add(at, () => nael?.Yell(BNpcNameId.Nael, yellId));

    private void Dynamo(float at) => world.Events.Add(at, () => nael?.Cast(Actions.LunarDynamo));

    private void Chariot(float at) => world.Events.Add(at, () => nael?.Cast(Actions.IronChariot));

    private void Beam(float at, PartyRole role) => world.Events.Add(at, () =>
    {
        if (hazards.Living(role) is { } target) nael?.Cast(Actions.ThermionicBeam, target);
    });

    private void RavenDive()
    {
        if (hazards.Living(state.RavenDive) is { } target) UcobRavenDive.Leap(world, nael, target);
    }

    private void Lightning(float at, float hitsAt, IReadOnlyList<PartyRole> roles)
    {
        List<SimCharacter> struck = [];
        world.Events.Add(at, () =>
        {
            struck.AddRange(roles.Select(hazards.Living).OfType<SimCharacter>());
            foreach (var target in struck) dragons[UcobDragon.Thunderwing]?.Cast(Actions.ChainLightning, target);
        });
        world.Events.Add(at + 1.03f, () =>
        {
            foreach (var target in struck.Where(t => t.IsAlive())) target.AddStatus(StatusId.Thunderstruck, 5f);
        });
        world.Events.Add(hitsAt, () =>
        {
            foreach (var target in struck.Where(t => t.IsAlive()).ToList())
                hazards.HelperAt(target.Position)?.Cast(Actions.ChainLightningExplosion, target);
        });
    }

    private void Fire(float tetherAt, float hitAt, PartyRole role)
    {
        SimCharacter? target = null;
        world.Events.Add(tetherAt, () =>
        {
            target = hazards.Living(role);
            if (target is not null) world.Tether(dragons[UcobDragon.Firehorn], target, TetherId.Fireball, hitAt - tetherAt);
        });
        world.Events.Add(hitAt, () =>
        {
            if (target.IsAlive()) dragons[UcobDragon.Firehorn]?.Cast(Actions.FirehornFireball, target);
        });
    }

    private void Wings(float at, PartyRole role) => world.Events.Add(at, () =>
    {
        if (hazards.FirstLiving([role, .. PerRole.All], 1).FirstOrDefault() is not { } target) return;
        state.WingSpots.Add(Planar.Flat(target.Position));
        hazards.WingsOfSalvation(dragons[UcobDragon.FangOfLight], target.Position);
    });

    private void Doom(float at, IReadOnlyList<PartyRole> roles)
    {
        world.Events.Add(at - 1.03f, () =>
        {
            foreach (var target in roles.Select(hazards.Living).OfType<SimCharacter>()) dragons[UcobDragon.TailOfDarkness]?.Cast(Actions.Deathstorm, target);
        });
        world.Events.Add(at, () =>
        {
            for (var i = 0; i < roles.Count; i++)
                if (hazards.Living(roles[i]) is { } target) hazards.Doom(target, DoomSeconds[i]);
        });
    }
}
