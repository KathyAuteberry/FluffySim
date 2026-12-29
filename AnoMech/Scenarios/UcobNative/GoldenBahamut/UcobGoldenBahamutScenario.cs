using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.GoldenBahamut;

// From Bahamut turning golden to his fall during the enrage cast. Teraflare and Phoenix's revive
// before it are left out: nothing in them is played.
public sealed class UcobGoldenBahamutScenario : IScenario
{
    public const float BecomeGoldenAt = 0.5f;
    public const float GoldenAt = 6.95f;
    public const float AppearsAt = 11.45f;
    public const float TargetableAt = 14.59f;
    public static readonly float[] MornAfahAt = [14.71f, 69.73f, 103.20f, 152.95f, 203.73f];
    public static readonly float[] AkhMornAt = [22.88f, 54.31f, 117.32f, 167.08f];
    public static readonly float[] ExaflareAt = [35.12f, 83.92f, 133.76f, 184.42f];
    public const float AkhMornSecondHitAfter = 6.07f;
    public const float AkhMornHitEvery = 1.07f;
    public const float MornAfahHitsAfter = 5.91f;
    // The tank who invulned an Akh Morn hands the boss over before the next one.
    public const float OffTankTakesOverAt = 66.75f;
    public const float MainTankTakesBackAt = 130.69f;
    public const float EnrageAt = 211.84f;
    public const float BahamutFallsAt = 216f;
    public const float EndsAt = 220f;

    public static int AkhMornHits(int index) => index + 3;

    public static float AkhMornLastHit(int index) => AkhMornAt[index] + AkhMornSecondHitAfter + (AkhMornHits(index) - 2) * AkhMornHitEvery;

    // Akh Morn 1 and 4 are shared by both tanks, 2 and 3 taken alone under an invuln.
    public static bool AkhMornShared(int index) => index is 0 or 3;

    public static PartyRole HolderAt(float time) => time >= OffTankTakesOverAt && time < MainTankTakesBackAt ? PartyRole.OffTank : PartyRole.MainTank;

    public string Name => "Full Phase";
    public IPhase Phase => UcobNativeZone.GoldenBahamut;
    public ushort? Bgm => UcobNativeZone.GoldenBahamutTransitionBgm;
    public float BgmSecondsAtStart => 22.0f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobGoldenBahamutAi()];
    public UcobGoldenBahamutState? LastState { get; private set; }
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    public IReadOnlyList<LearnMarker> LearnTimeline { get; } =
        MornAfahAt.Select((t, i) => new LearnMarker(t + MornAfahHitsAfter, $"Morn Afah {i + 1}"))
            .Concat(AkhMornAt.Select((t, i) => new LearnMarker(t + AkhMornSecondHitAfter - 2f, $"Akh Morn {i + 1}")))
            .Concat(ExaflareAt.Select((t, i) => new LearnMarker(t + UcobExaflareSet.FirstTelegraphAfterCast, $"Exaflare {i + 1}")))
            .OrderBy(m => m.Time).ToList();

    private readonly UcobGoldenBahamutSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobHazards hazards = null!;
    private SimEnemy? bahamut;

    public void RunInstanceEvents(SimWorld world) => world.Events.Add(13.1f, () => world.SwitchBgm(UcobNativeZone.GoldenBahamut.Bgm));

    public void RunLeadIn(SimWorld worldParam) => bahamut = UcobGoldenBahamutSpawn.Golden(worldParam, golden: false);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var state = LastState = new UcobGoldenBahamutState(world.Rng, settings.Overrides);
        hazards = new UcobHazards(world, 20);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobGoldenBahamutState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(BecomeGoldenAt, () => bahamut?.Cast(Actions.BecomeGolden));
        world.Events.Add(GoldenAt, () => bahamut?.AddStatus(StatusId.LohsDaih, 0f, GoldenForm));
        world.Events.Add(AppearsAt, () => bahamut?.PlayActionTimeline(TimelineId.GoldenBahamutAppears));
        world.Events.Add(TargetableAt, () =>
        {
            bahamut?.SetTargetable(true);
            FollowHolder();
        });
        for (var i = 0; i < MornAfahAt.Length; i++) MornAfah(MornAfahAt[i], state.MornAfahTargets[i]);
        for (var i = 0; i < AkhMornAt.Length; i++) AkhMorn(i);
        foreach (var set in state.Exaflares) set.Launch(world, () => bahamut, hazards);
        world.Events.Add(OffTankTakesOverAt, FollowHolder);
        world.Events.Add(MainTankTakesBackAt, FollowHolder);
        world.Events.Add(EnrageAt, () => bahamut?.Cast(Actions.MornAfahEnrage, hazards.Living(HolderAt(EnrageAt))));
        world.Events.Add(BahamutFallsAt, () => bahamut?.Defeat());
        world.Events.Add(EndsAt, () => { });
    }

    public void Tick(float delta, float elapsed) => hazards?.Tick();

    private void FollowHolder() => bahamut?.SetTarget(hazards.Living(HolderAt(world.Events.Elapsed)));

    private void MornAfah(float at, PartyRole target) => world.Events.Add(at, () =>
    {
        if (hazards.FirstLiving([target, .. PerRole.All], 1).FirstOrDefault() is { } member) bahamut?.Cast(Actions.MornAfah, member);
    });

    private void AkhMorn(int index)
    {
        SimCharacter? tank = null;
        world.Events.Add(AkhMornAt[index], () =>
        {
            tank = hazards.Living(HolderAt(AkhMornAt[index]));
            if (tank is not null) bahamut?.Cast(Actions.AkhMorn, tank);
        });
        for (var hit = 1; hit < AkhMornHits(index); hit++)
            world.Events.Add(AkhMornAt[index] + AkhMornSecondHitAfter + (hit - 1) * AkhMornHitEvery, () =>
            {
                if (tank is { } t && t.IsAlive()) bahamut?.Cast(Actions.AkhMornFollowUp, t);
            });
    }
}
