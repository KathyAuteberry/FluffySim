using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative;

public static class UcobNativeActions
{
    private static EnemyAction Instant(uint id, params IEnemyActionEffect[] effects) => new(id)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = effects,
        Timing = new() { ImpactDelay = 0.7f },
    };

    private static EnemyAction Lock(uint id, float animationLock, params IEnemyActionEffect[] effects) => new(id)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = effects,
        Timing = new() { ImpactDelay = 0.7f },
    };

    private static EnemyAction Visual(uint id) => new(id) { Cast = new() { AnimationLock = 1.6f } };

    private static EnemyAction Dive(uint id) => Lock(id, 1.6f, Damage(Lethal));

    private static float Radians(float degrees) => float.DegreesToRadians(degrees);

    // Spread attacks: on its own player it is survivable, two overlapping ones are not.
    private static readonly IEnemyActionEffect[] Spread = [OnTarget(Damage()), OnOthers(Damage(Lethal))];
    private static readonly IEnemyActionEffect[] AreaTankBuster = [OnTarget(Damage(TankBuster)), OnOthers(Damage(Lethal))];

    // -- Twintania --
    public static readonly EnemyAction TwintaniaAttack = Instant(ActionId.TwintaniaAttack, Damage());
    public static readonly EnemyAction Plummet = new(ActionId.Plummet)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = Radians(60f) },
        Effects = [OnTarget(Damage(VulnerableTo(StatusId.SlashingResistanceDownII))), OnOthers(Damage(TankBuster))],
        Timing = new() { ImpactDelay = 0.7f },
    };
    public static readonly EnemyAction DeathSentence = Lock(ActionId.DeathSentence, 1.6f, Damage(VulnerableTo(StatusId.SlashingResistanceDownII), TankBuster),
        ApplyStatus(StatusId.SlashingResistanceDownII, 15f));
    public static readonly EnemyAction Twister = Visual(ActionId.Twister);
    public static readonly EnemyAction TwintaniaFireball = Instant(ActionId.TwintaniaFireball, Damage(split: Distribution.Stack(4)));
    public static readonly EnemyAction LiquidHell = Instant(ActionId.LiquidHell, Damage());
    public static readonly EnemyAction Generate = Visual(ActionId.Generate);
    public static readonly EnemyAction DeepHatch = Instant(ActionId.DeepHatch, Damage(Lethal));
    public static readonly EnemyAction TwistingDive = Dive(ActionId.TwistingDive);
    public static readonly EnemyAction AethericProfusion = Lock(ActionId.AethericProfusion, 1.6f, Damage(), Resolve(ctx =>
    {
        foreach (var hit in ctx.Hits.Where(h => !h.HasStatus(StatusId.Neurolink))) ctx.Kill(hit, "stood outside a Neurolink");
    }));

    private const uint TwisterKnockback = 111;

    public static EnemyAction TwisterExplosion(SimCharacter victim) => new(ActionId.TwisterExplosion)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [OnOnly(victim, Damage(Lethal)), OnAllBut(victim, Damage(), Knockback(TwisterKnockback, 0.6f))],
        Timing = new() { ImpactDelay = 0.2f },
        DeathExplanation = "touched a Twister",
    };

    // The orb's own blast kills everyone else it reaches.
    public static EnemyAction Hatch(SimCharacter taker) => new(ActionId.Hatch)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [OnOnly(taker, Damage(), ApplyStatus(StatusId.ManaHypersensitivity, 16f)), OnAllBut(taker, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.7f },
    };

    // -- Nael --
    public static readonly EnemyAction NaelAttack = Instant(ActionId.NaelAttack, Damage());
    public static readonly EnemyAction BahamutsClaw = Instant(ActionId.BahamutsClaw, Damage());
    public static readonly EnemyAction Ravensbeak = Lock(ActionId.Ravensbeak, 1.6f, Damage(TankBuster));
    public static readonly EnemyAction HeavensfallCast = Visual(ActionId.HeavensfallCast);
    // The pillar pushes everyone 9.4-10y; only its core is lethal. UNVERIFIED: how wide that core is.
    public static readonly EnemyAction Heavensfall = Instant(ActionId.Heavensfall, Damage(split: Distribution.Falloff(4f)), Push(10f, 18f, 0.4f));
    // Weaker with distance from the centre. UNVERIFIED: how close kills.
    public static readonly EnemyAction SeventhUmbralEra = Instant(ActionId.SeventhUmbralEra, Damage(split: Distribution.Falloff(4f)), Push(11f, 18f, 0.4f));
    public static readonly EnemyAction CalamitousFlame = Instant(ActionId.CalamitousFlame, Damage());
    // A tank limit break 2 is enough too, but the scenario always fills three bars.
    public static readonly EnemyAction CalamitousBlaze = Instant(ActionId.CalamitousBlaze, Damage(VulnSpec.None.ProtectedByLevelThree(), Lethal))
        with { DeathExplanation = "Calamitous Blaze hit without a tank limit break" };
    public static readonly EnemyAction ThermionicBurst = new(ActionId.ThermionicBurst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = Radians(11.25f) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
    };
    public static readonly EnemyAction IronChariot = Lock(ActionId.IronChariot, 1.6f, Damage(Lethal));
    public static readonly EnemyAction LunarDynamo = new(ActionId.LunarDynamo)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { Size = 6f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.7f },
    };
    // UNVERIFIED: the smallest stack that lives.
    public static readonly EnemyAction ThermionicBeam = Lock(ActionId.ThermionicBeam, 1.1f, Damage(split: Distribution.Stack(4)));
    public static readonly EnemyAction RavenDive = Lock(ActionId.RavenDive, 1.1f, Damage(), OnOthers(Push(50f, 25f)));
    public static readonly EnemyAction MegaflareRaidwide = Lock(ActionId.MegaflareRaidwide, 1.6f, Damage());
    public static readonly EnemyAction Hypernova = Instant(ActionId.Hypernova, Damage());
    public static readonly EnemyAction MeteorStream = Instant(ActionId.MeteorStream, Spread);
    public static readonly EnemyAction DalamudDive = Lock(ActionId.DalamudDive, 1.6f, AreaTankBuster);
    public static readonly EnemyAction BahamutsFavor = Visual(ActionId.BahamutsFavor);
    public static readonly EnemyAction LunarDive = Dive(ActionId.LunarDive);

    public static readonly EnemyAction FirehornFireball = Instant(ActionId.FirehornFireball, Damage(),
        Element(StatusId.Firescorched, StatusId.Icebitten));
    public static readonly EnemyAction Iceball = Instant(ActionId.Iceball, Damage(), Element(StatusId.Icebitten, StatusId.Firescorched));
    public static readonly EnemyAction ChainLightning = Instant(ActionId.ChainLightning, Damage(Harmless));
    public static readonly EnemyAction ChainLightningExplosion = Instant(ActionId.ChainLightningExplosion, Damage(),
        OnOthers(ApplyStatus(StatusId.Paralysis, 6f)));
    public static readonly EnemyAction Deathstorm = Instant(ActionId.Deathstorm);
    public static readonly EnemyAction WingsOfSalvation = Lock(ActionId.WingsOfSalvation, 1.1f, Damage(Lethal));

    public static EnemyAction Cauterize(UcobDragon dragon) => Cauterizes[(int)dragon];

    private static readonly EnemyAction[] Cauterizes =
    [
        Dive(ActionId.CauterizeFirehorn), Dive(ActionId.CauterizeIceclaw), Dive(ActionId.CauterizeThunderwing),
        Dive(ActionId.CauterizeTail), Dive(ActionId.CauterizeFang),
    ];

    private const float ElementDuration = 60f;

    // The opposite element cancels out; the same one twice kills.
    private static IEnemyActionEffect Element(ushort own, ushort opposite) => Resolve(ctx =>
    {
        foreach (var hit in ctx.Hits)
        {
            if (hit.HasStatus(opposite)) hit.RemoveStatus(opposite);
            else if (hit.HasStatus(own)) ctx.Kill(hit, "hit by the same element twice");
            else ctx.AddStatus(hit, own, ElementDuration);
        }
    });

    // -- Bahamut Prime --
    public static readonly EnemyAction BahamutAttack = Instant(ActionId.BahamutAttack, Damage());
    public static readonly EnemyAction FlareBreath = new(ActionId.FlareBreath)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { Size = Radians(46f) },
        Effects = [OnTarget(Damage(TankBuster)), OnOthers(Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.7f },
    };
    public static readonly EnemyAction Flatten = Lock(ActionId.Flatten, 1.6f, Damage(TankBuster));
    public static readonly EnemyAction Gigaflare = Lock(ActionId.Gigaflare, 2.1f, Damage());
    public static readonly EnemyAction TempestWing = Visual(ActionId.TempestWing);
    public static readonly EnemyAction TempestWingExplosion = Instant(ActionId.TempestWingExplosion, AreaTankBuster);
    public static readonly EnemyAction EarthShakerCast = Visual(ActionId.EarthShakerCast);
    public static readonly EnemyAction MegaflareSpread = Instant(ActionId.MegaflareSpread, Spread);
    public static readonly EnemyAction MegaflarePuddle = Lock(ActionId.MegaflarePuddle, 0.6f, Damage(TankBuster));
    public static readonly EnemyAction MegaflareDive = Dive(ActionId.MegaflareDive);
    public static readonly EnemyAction MegaflareStrike = Instant(ActionId.MegaflareStrike, Damage(), Resolve(ctx =>
    {
        foreach (var hit in ctx.Hits.Where(h => !TankLimitBreak.HasLevelThree(h))) ctx.Kill(hit, "a Megaflare tower was left empty");
    }));
    public static readonly EnemyAction MegaflareTower = new(ActionId.MegaflareTower)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.5f },
    };

    public static EnemyAction MegaflareStack(int players) => Instant(ActionId.MegaflareStack, Damage(VulnSpec.None.ProtectedByLevelThree(), split: Distribution.Stack(players)));

    // One volley's cones: the second one to catch a player kills.
    public static EnemyAction EarthShaker(HashSet<SimCharacter> alreadyHit) => new(ActionId.EarthShaker)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { Size = Radians(45f) },
        Effects = [Damage(), Resolve(ctx =>
        {
            foreach (var hit in ctx.Hits)
                if (!alreadyHit.Add(hit)) ctx.Kill(hit, "caught by two Earth Shakers");
        })],
        Timing = new() { ImpactDelay = 0.7f },
    };

    public static EnemyAction Trio(uint actionId) => Visual(actionId);

    // -- Golden Bahamut --
    public static readonly EnemyAction BecomeGolden = Visual(ActionId.BecomeGolden);
    // UNVERIFIED: the smallest stack that lives; the guide asks for all eight.
    public static readonly EnemyAction MornAfah = Lock(ActionId.MornAfah, 1.6f, Damage(split: Distribution.Stack(8)));
    public static readonly EnemyAction MornAfahEnrage = Visual(ActionId.MornAfahEnrage);
    // Each hit lands on whoever the boss targets, and on anyone within 4y of them.
    public static readonly EnemyAction AkhMorn = Lock(ActionId.AkhMorn, 0.1f, Damage(TankBuster));
    public static readonly EnemyAction AkhMornFollowUp = Instant(ActionId.AkhMornFollowUp, Damage(TankBuster));
    public static readonly EnemyAction Exaflare = Lock(ActionId.Exaflare, 3.1f);
    public static readonly EnemyAction ExaflareFirst = new(ActionId.ExaflareFirst)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.52f },
        DeathExplanation = "caught by an Exaflare",
    };
    public static readonly EnemyAction ExaflareRest = new(ActionId.ExaflareRest)
    {
        Cast = new() { AnimationLock = 1.5f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.22f },
        DeathExplanation = "caught by an Exaflare",
    };
}
