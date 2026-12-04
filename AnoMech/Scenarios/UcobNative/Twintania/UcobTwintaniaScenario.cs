using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Twintania;

// Fight time 0 is the pull. The pushes are those of a party that skips the second round of each part.
public sealed class UcobTwintaniaScenario : IScenario
{
    public static readonly Vector3 NorthWest = new(-7.9f, 0f, -3.96f);
    public static readonly Vector3 NorthEast = new(7.22f, 0f, -4.32f);
    public static readonly Vector3 South = new(0.12f, 0f, 8.96f);

    public static readonly float[] TwisterCasts = [11.01f, 68.13f, 120.57f];
    public const float TwisterHitsAfter = 1.97f;
    public const float FirstFireballHits = 16.23f;
    public const float SecondFireballHits = 100.08f;
    public static readonly float[] DeathSentences = [20.33f, 55.88f, 105.20f];
    public const float LiquidHellEvery = 1.16f;
    public const int LiquidHellCount = 5;
    public static readonly float[] BaitedLiquidHells = [35.83f, 48.04f, 80.65f, 129.98f];
    public const float RandomLiquidHellAt = 93.04f;
    public const float FirstHatchSpawns = 41.52f;
    public const float SecondHatchSpawns = 63.94f;
    public const float FirstPairSpawns = 86.42f;
    public const float SecondPairSpawns = 116.43f;
    public const float FirstMove = 28.6f;
    public const float SecondMove = 73.4f;

    public string Name => "Full Phase";
    public IPhase Phase => UcobNativeZone.Twintania;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobTwintaniaAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    // UNVERIFIED to the yalm: players at 16.9 were passed over and one at 18.6 was picked.
    private const float BaitDistance = 18f;

    private readonly UcobTwintaniaSettingsWindow settings = new();
    private SimWorld world = null!;
    private UcobTwintaniaState state = null!;
    private UcobHazards hazards = null!;
    private UcobHatches hatches = null!;
    private SimEnemy? twintania;

    // Who holds Twintania: the tanks swap after each Death Sentence.
    public static PartyRole HolderAt(float time)
        => DeathSentences.Count(d => time >= d + 5f) % 2 == 0 ? PartyRole.MainTank : PartyRole.OffTank;

    public void RunLeadIn(SimWorld worldParam)
        => twintania = UcobNativeSpawn.Twintania(worldParam, new Placement(NorthWest, float.DegreesToRadians(135f)));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobTwintaniaState(world.Rng, settings.Overrides);
        hazards = new UcobHazards(world, 8);
        hatches = new UcobHatches(world, hazards);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobTwintaniaState>)AiStrats[idx]).Run(state, world);

        Hold(0f);
        foreach (var at in DeathSentences) Hold(at + 5f);

        Attacks(0.8f, 6.0f);
        Cleave(6.87f);
        Fireball(10.92f, FirstFireballHits, state.FirstFireball);
        Twister(0);
        DeathSentence(DeathSentences[0]);
        Push(26.43f, 27.81f);
        world.Events.Add(FirstMove, () => twintania?.MoveTo(NorthEast, 4f));

        Attacks(36.0f, 41.0f);
        BaitedLiquidHell(BaitedLiquidHells[0]);
        Generate(FirstHatchSpawns, [state.FirstHatch]);
        BaitedLiquidHell(BaitedLiquidHells[1]);
        DeathSentence(DeathSentences[1]);
        Generate(SecondHatchSpawns, [state.SecondHatch]);
        Twister(1);
        Push(71.26f, 72.32f);
        world.Events.Add(SecondMove, () => twintania?.MoveTo(South, 4f));

        BaitedLiquidHell(BaitedLiquidHells[2]);
        Generate(FirstPairSpawns, state.FirstHatchPair);
        Fireball(92.77f, SecondFireballHits, state.SecondFireball);
        RandomLiquidHell(RandomLiquidHellAt, () => hazards.Living(state.RandomLiquidHell));
        Attacks(101.0f, 104.0f);
        DeathSentence(DeathSentences[2]);
        Cleave(112.33f);
        Generate(SecondPairSpawns, state.SecondHatchPair);
        Twister(2);
        Cleave(127.71f);
        BaitedLiquidHell(BaitedLiquidHells[3]);
        world.Events.Add(135.81f, () => twintania?.SetTargetable(false));
        Push(135.90f, 137.28f);
        world.Events.Add(140.00f, () => twintania?.PlayActionTimeline(TimelineId.TwintaniaVanish));
        world.Events.Add(143.0f, () => { });
    }

    public void Tick(float delta, float elapsed)
    {
        hazards?.Tick();
        hatches?.Tick();
    }

    private SimCharacter? Holder => hazards.Living(HolderAt(world.Events.Elapsed));

    private void Hold(float at) => world.Events.Add(at, () =>
    {
        twintania?.SetTarget(Holder, follow: false);
        twintania?.KeepFacing(Holder);
    });

    private void Attacks(float from, float to)
    {
        for (var at = from; at <= to; at += 3.03f) world.Events.Add(at, () => twintania?.Cast(Actions.TwintaniaAttack, Holder));
    }

    private void Cleave(float at) => world.Events.Add(at, () => twintania?.Cast(Actions.Plummet, Holder));

    private void DeathSentence(float at) => world.Events.Add(at, () => twintania?.Cast(Actions.DeathSentence, Holder));

    private void Fireball(float iconAt, float hitAt, PartyRole role)
    {
        SimCharacter? target = null;
        world.Events.Add(iconAt, () =>
        {
            target = hazards.Living(role);
            target?.AttachLockonVfx(LockonId.Fireball);
        });
        world.Events.Add(hitAt, () =>
        {
            if (target.IsAlive()) twintania?.Cast(Actions.TwintaniaFireball, target);
        });
    }

    private void Twister(int index)
    {
        world.Events.Add(TwisterCasts[index], () => twintania?.Cast(Actions.Twister));
        hazards.Twisters(TwisterCasts[index] + TwisterHitsAfter, state.Twisters[index]);
    }

    private void Generate(float spawnsAt, IReadOnlyList<PartyRole> targets)
    {
        world.Events.Add(spawnsAt, () =>
        {
            foreach (var target in targets.Select(hazards.Living).OfType<SimCharacter>()) hatches.Spawn(twintania, target);
        });
        world.Events.Add(spawnsAt + 0.14f, () => twintania?.Cast(Actions.Generate));
    }

    // Each puddle picks anyone far enough out again, not the farthest, or anyone if nobody is.
    private void BaitedLiquidHell(float at)
    {
        for (var i = 0; i < LiquidHellCount; i++)
        {
            var puddle = i;
            world.Events.Add(at + i * LiquidHellEvery, () =>
            {
                if (LiquidHellBaiter(puddle) is { } target) hazards.LiquidHell(twintania, target.Position);
            });
        }
    }

    private SimCharacter? LiquidHellBaiter(int puddle)
    {
        var order = state.LiquidHellOrders[puddle].Where(r => r != HolderAt(world.Events.Elapsed)).Select(hazards.Living).OfType<SimCharacter>().ToList();
        return order.FirstOrDefault(m => twintania is { } boss && UcobHazards.Flat(m.Position, boss.Position) > BaitDistance) ?? order.FirstOrDefault();
    }

    // The whole set follows one player wherever they stand.
    private void RandomLiquidHell(float at, System.Func<SimCharacter?> pick)
    {
        SimCharacter? target = null;
        for (var i = 0; i < LiquidHellCount; i++)
        {
            var first = i == 0;
            world.Events.Add(at + i * LiquidHellEvery, () =>
            {
                if (first) target = pick();
                if (target.IsAlive()) hazards.LiquidHell(twintania, target!.Position);
            });
        }
    }

    private void Push(float animationAt, float neurolinkAt)
    {
        world.Events.Add(animationAt, () => twintania?.PlayActionTimeline(TimelineId.NeurolinkDrop));
        world.Events.Add(neurolinkAt, () =>
        {
            if (twintania is { } boss) hazards.AddNeurolink(boss.Position);
        });
    }
}
