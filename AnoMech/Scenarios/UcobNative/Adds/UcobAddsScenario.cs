using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UcobNative.Twintania;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Adds;

// Time 0 is Bahamut's Favor reaching Twintania and Nael. Two rotations of the same loop; the
// second swaps the Megaflare and the tank busters.
public sealed class UcobAddsScenario : IScenario
{
    public static readonly Vector3 TwintaniaSpot = new(-1.5f, 0f, -12f);
    public static readonly Vector3 NaelSpot = new(1.5f, 0f, -12f);

    public const float BossesMoveAt = 1.43f;
    public static readonly float[] ClawsAt = [9.60f, 66.27f];
    public const float ClawEvery = 0.8f;
    public const int Claws = 5;
    public static readonly float[] PlummetAt = [9.60f, 66.31f];
    public static readonly float[] LiquidHellAt = [12.89f, 75.59f];
    public const float LiquidHellEvery = 1.16f;
    public static readonly float[] HatchesAt = [18.62f, 81.43f];
    public const float GenerateAfterHatches = 0.09f;
    // Two per rotation: after the Hatches and after Nael's line.
    public static readonly float[] TwisterCasts = [23.86f, 41.02f, 86.72f, 103.72f];
    public static readonly float[] QuoteAt = [28.56f, 91.36f];
    public static readonly float[][] LineAt = [[33.66f, 36.73f, 39.88f], [96.47f, 99.53f, 102.69f]];
    // UNVERIFIED: the second Megaflare, which no recording reached.
    public static readonly float[] MegaflareAt = [48.99f, 125.88f];
    public static readonly float[] DeathSentenceAt = [58.15f, 114.04f];
    public static readonly float[] RavensbeakAt = [58.15f, 114.78f];
    public const float SwapAfterBusters = 4.2f;
    public const float RavenDiveWalkBackAfter = 1.5f;
    // The party's damage decides when they fall; a strong party kills them during the second loop's
    // last Twisters. The sim plays the whole second loop, then both fall together.
    public const float BossesFallAt = 132f;
    public const float NaelFallsLineAfter = 1f;
    public const float EndsAt = 137f;

    public string Name => "Full Phase";
    public IPhase Phase => UcobNativeZone.Adds;
    public float BgmSecondsAtStart => 354.0f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobAddsAi()];
    public bool SupportsLearnMode => true;
    public IReadOnlyList<LearnNote> LearnNotes { get; private set; } = [];
    public UcobAddsState? LastState { get; private set; }
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    public IReadOnlyList<LearnMarker> LearnTimeline { get; } = Enumerable.Range(0, UcobAddsState.Rotations).SelectMany(r => new LearnMarker[]
    {
        new(PlummetAt[r], "Plummet + Claw"),
        new(LiquidHellAt[r], "Liquid Hell"),
        new(TwisterCasts[2 * r] + UcobTwintaniaScenario.TwisterHitsAfter, "Hatches + Twisters"),
        new(LineAt[r][0], "Line 1"),
        new(LineAt[r][1], "Line 2"),
        new(LineAt[r][2], "Line 3"),
        new(TwisterCasts[2 * r + 1] + UcobTwintaniaScenario.TwisterHitsAfter, "Twisters"),
        new(MegaflareAt[r], "Megaflare"),
        new(DeathSentenceAt[r], "Tank busters"),
    }).Append(new LearnMarker(BossesFallAt, "Both fall")).OrderBy(m => m.Time).ToList();

    private readonly UcobAddsSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobAddsState state = null!;
    private UcobHazards hazards = null!;
    private UcobHatches hatches = null!;
    private SimEnemy? twintania;
    private SimEnemy? nael;

    public void RunLeadIn(SimWorld worldParam)
    {
        twintania = UcobNativeSpawn.Twintania(worldParam, new Placement(new Vector3(-5.5f, 0f, -11f), 0f));
        nael = UcobNativeSpawn.Nael(worldParam, new Placement(new Vector3(5.5f, 0f, -11f), 0f));
        worldParam.Map.BattleTalk(BNpcNameId.Nael, BattleTalkId.AddsAppear, 3000);
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UcobAddsState(world.Rng, settings.Overrides);
        LearnNotes = [.. Enumerable.Range(0, UcobAddsState.Rotations).Select(r => UcobNaelQuotes.Note(state.LineYells[r], QuoteAt[r], LineAt[r][2]))];
        hazards = new UcobHazards(world, 8);
        hazards.AddAllNeurolinks();
        hatches = new UcobHatches(world, hazards);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobAddsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(BossesMoveAt, () =>
        {
            twintania?.MoveTo(TwintaniaSpot);
            nael?.MoveTo(NaelSpot);
            TargetHolders();
        });
        for (var r = 0; r < UcobAddsState.Rotations; r++)
        {
            PlummetAndClaws(r);
            BaitedLiquidHell(r);
            Generate(r);
            Twister(2 * r);
            Line(r);
            Twister(2 * r + 1);
            Megaflare(MegaflareAt[r]);
            TankBusters(r);
        }
        BothFall();
        world.Events.Add(EndsAt, () => { });
    }

    public void Tick(float delta, float elapsed)
    {
        hazards?.Tick();
        hatches?.Tick();
    }

    // The tanks swap after each pair of tank busters, each taking the other's boss.
    public static PartyRole TwintaniaHolderAt(float time)
        => RavensbeakAt.Count(at => time >= at + SwapAfterBusters) % 2 == 0 ? PartyRole.MainTank : PartyRole.OffTank;

    public static PartyRole NaelHolderAt(float time) => TwintaniaHolderAt(time) == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private SimCharacter? TwintaniaHolder => hazards.Living(TwintaniaHolderAt(world.Events.Elapsed));
    private SimCharacter? NaelHolder => hazards.Living(NaelHolderAt(world.Events.Elapsed));

    private void TargetHolders()
    {
        twintania?.SetTarget(TwintaniaHolder, follow: false);
        twintania?.KeepFacing(TwintaniaHolder);
        nael?.SetTarget(NaelHolder, follow: false);
        nael?.KeepFacing(NaelHolder);
    }

    private void PlummetAndClaws(int rotation)
    {
        world.Events.Add(PlummetAt[rotation], () => twintania?.Cast(Actions.Plummet, TwintaniaHolder));
        for (var i = 0; i < Claws; i++)
            world.Events.Add(ClawsAt[rotation] + i * ClawEvery, () => nael?.Cast(Actions.BahamutsClaw, NaelHolder));
    }

    // Each puddle picks anyone far enough out, not the farthest, or anyone if nobody is.
    private void BaitedLiquidHell(int rotation)
    {
        for (var i = 0; i < 5; i++)
        {
            var order = state.LiquidHellOrders[5 * rotation + i];
            world.Events.Add(LiquidHellAt[rotation] + i * LiquidHellEvery, () =>
            {
                var living = order.Where(r => r != TwintaniaHolderAt(world.Events.Elapsed)).Select(hazards.Living).OfType<SimCharacter>().ToList();
                var target = living.FirstOrDefault(m => twintania is { } boss
                    && UcobHazards.Flat(m.Position, boss.Position) > UcobTwintaniaScenario.BaitDistance) ?? living.FirstOrDefault();
                if (target is not null) hazards.LiquidHell(twintania, target.Position);
            });
        }
    }

    private void Generate(int rotation)
    {
        world.Events.Add(HatchesAt[rotation], () =>
        {
            foreach (var target in state.Hatches(rotation).Select(hazards.Living).OfType<SimCharacter>()) hatches.Spawn(twintania, target);
        });
        world.Events.Add(HatchesAt[rotation] + GenerateAfterHatches, () => twintania?.Cast(Actions.Generate));
    }

    private void Twister(int index)
    {
        world.Events.Add(TwisterCasts[index], () => twintania?.Cast(Actions.Twister));
        hazards.Twisters(TwisterCasts[index] + UcobTwintaniaScenario.TwisterHitsAfter, state.Twisters[index]);
    }

    private void Line(int rotation)
    {
        world.Events.Add(QuoteAt[rotation], () => nael?.Yell(BNpcNameId.Nael, state.LineYells[rotation]));
        var mechanics = state.Line(rotation);
        for (var i = 0; i < mechanics.Count; i++)
        {
            var at = LineAt[rotation][i];
            var mechanic = mechanics[i];
            if (mechanic == UcobNaelQuotes.Dynamo) world.Events.Add(at, () => nael?.Cast(Actions.LunarDynamo));
            else if (mechanic == UcobNaelQuotes.Chariot) world.Events.Add(at, () => nael?.Cast(Actions.IronChariot));
            else if (mechanic == UcobNaelQuotes.Beam) world.Events.Add(at, () =>
            {
                if (hazards.FirstLiving([state.Beams[rotation], .. PerRole.All], 1).FirstOrDefault() is { } target) nael?.Cast(Actions.ThermionicBeam, target);
            });
            else RavenDive(at, state.RavenDives[rotation]);
        }
    }

    // She leaps onto her target, then her tank brings her back.
    private void RavenDive(float at, PartyRole role)
    {
        world.Events.Add(at, () =>
        {
            if (hazards.FirstLiving([role, .. PerRole.All], 1).FirstOrDefault() is { } target) UcobRavenDive.Leap(world, nael, target);
        });
        world.Events.Add(at + RavenDiveWalkBackAfter, () =>
        {
            nael?.MoveTo(NaelSpot);
            nael?.KeepFacing(NaelHolder);
        });
    }

    private void Megaflare(float at) => world.Events.Add(at, () => nael?.Cast(Actions.MegaflareRaidwide));

    private void BothFall()
    {
        world.Events.Add(BossesFallAt, () =>
        {
            twintania?.Defeat();
            nael?.Defeat();
        });
        world.Events.Add(BossesFallAt + NaelFallsLineAfter, () => world.Map.BattleTalk(BNpcNameId.Nael, BattleTalkId.NaelFalls, 3000));
    }

    private void TankBusters(int rotation)
    {
        world.Events.Add(DeathSentenceAt[rotation], () => twintania?.Cast(Actions.DeathSentence, TwintaniaHolder));
        world.Events.Add(RavensbeakAt[rotation], () => nael?.Cast(Actions.Ravensbeak, NaelHolder));
        world.Events.Add(RavensbeakAt[rotation] + SwapAfterBusters, TargetHolders);
    }
}
