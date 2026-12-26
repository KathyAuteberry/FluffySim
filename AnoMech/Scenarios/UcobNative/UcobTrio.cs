using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative;

// What the six trios share: the three bosses, how they leave and return, and Bahamut's own attacks.
public sealed class UcobTrio
{
    public const float CastAt = 2f;
    public const float VanishAt = CastAt + 6.04f;
    public const float BossesAppearAt = CastAt + 7.15f;
    public const float TwisterAfterDive = 0.99f;

    private readonly SimWorld world;
    public UcobHazards Hazards { get; }
    public SimEnemy? Bahamut { get; }
    public SimEnemy? Nael { get; }
    public SimEnemy? Twintania { get; }

    public UcobTrio(SimWorld world, uint trioActionId, SimEnemy? bahamut, int helpers, bool meteors = false)
    {
        this.world = world;
        Hazards = new UcobHazards(world, helpers, meteors);
        Hazards.AddAllNeurolinks();
        Bahamut = bahamut;
        Nael = UcobNativeSpawn.Nael(world, default, visible: false);
        Twintania = UcobNativeSpawn.Twintania(world, default, visible: false);
        world.Events.Add(0f, () =>
        {
            Bahamut?.SetTarget(MainTank, follow: false);
            Bahamut?.KeepFacing(MainTank);
        });
        world.Events.Add(CastAt, () => Bahamut?.Cast(Actions.Trio(trioActionId)));
        world.Events.Add(VanishAt, () => Vanish(Bahamut));
    }

    public static SimEnemy? SpawnBahamut(SimWorld world) => UcobNativeSpawn.BahamutPrime(world, new Placement(Vector3.Zero, float.Pi));

    public SimCharacter? MainTank => Hazards.Living(PartyRole.MainTank);

    public SimCharacter? Living(PartyRole role) => Hazards.Living(role);

    public IEnumerable<SimCharacter> Living(IEnumerable<PartyRole> roles) => roles.Select(Hazards.Living).OfType<SimCharacter>().ToList();

    public void AppearAt(float at, SimEnemy? boss, Func<Placement> placement)
    {
        world.Events.Add(at, () =>
        {
            boss?.KeepFacing(null);
            boss?.SetPosition(placement());
        });
        world.Events.Add(at + 0.05f, () => boss?.PlayActionTimeline(ReferenceEquals(boss, Twintania) ? TimelineId.TwintaniaAppear : TimelineId.Appear));
    }

    public void VanishesAt(float at, SimEnemy? boss) => world.Events.Add(at, () => Vanish(boss));

    private void Vanish(SimEnemy? boss)
    {
        boss?.SetTargetable(false);
        boss?.PlayActionTimeline(ReferenceEquals(boss, Twintania) ? TimelineId.TwintaniaVanish : TimelineId.Vanish);
    }

    public void BahamutReturns(float appearsAt, float targetableAt)
    {
        AppearAt(appearsAt, Bahamut, () => new Placement(Vector3.Zero, Bahamut?.Rotation ?? 0f));
        world.Events.Add(targetableAt, () =>
        {
            Bahamut?.SetTargetable(true);
            Bahamut?.SetTarget(MainTank, follow: false);
            Bahamut?.KeepFacing(MainTank);
        });
    }

    // A dive along the boss's facing; with a target, aimed at them as the cast begins.
    public void Dive(float at, SimEnemy? boss, EnemyAction dive, Func<SimCharacter?>? target = null)
    {
        world.Events.Add(at, () =>
        {
            if (boss is not null && target?.Invoke() is { } aim) boss.SetRotation(new Placement(boss.Position, boss.Rotation).Face(aim.Position).Rotation);
            boss?.Cast(dive);
        });
        VanishesAt(at + 4.9f, boss);
    }

    public void Gigaflare(float at) => world.Events.Add(at, () => Bahamut?.Cast(Actions.Gigaflare));

    public void Icons(float at, IReadOnlyList<PartyRole> roles, uint icon) => world.Events.Add(at, () =>
    {
        foreach (var target in Living(roles)) target.AttachLockonVfx(icon);
    });

    public void MegaflareStack(float at, PartyRole target, int players) => world.Events.Add(at, () =>
    {
        if (Living(target) is { } member) Hazards.HelperAt(Vector3.Zero)?.Cast(Actions.MegaflareStack(players), member);
    });

    public void MegaflarePuddles(float at, IReadOnlyList<PartyRole> roles) => world.Events.Add(at, () =>
    {
        foreach (var target in Living(roles)) Hazards.HelperAt(target.Position)?.Cast(Actions.MegaflarePuddle, target.Position);
    });

    public void MeteorStreams(float at, IReadOnlyList<PartyRole> roles) => world.Events.Add(at, () =>
    {
        foreach (var target in Living(roles)) Hazards.MeteorStream(target);
    });

    public void EarthShakers(float iconsAt, float castAt, IReadOnlyList<PartyRole> roles)
    {
        Icons(iconsAt, roles, LockonId.Earthshaker);
        List<(SimEnemy? Helper, Vector3 Spot)> cones = [];
        // The cones are drawn along the helper's model, which a turn reaches only on a later frame.
        world.Events.Add(castAt - 0.1f, () =>
        {
            var centre = Bahamut?.Position ?? Vector3.Zero;
            foreach (var target in Living(roles))
                cones.Add((Hazards.HelperAt(centre, new Placement(centre, 0f).Face(target.Position).Rotation), target.Position));
        });
        world.Events.Add(castAt, () =>
        {
            Bahamut?.Cast(Actions.EarthShakerCast);
            HashSet<SimCharacter> hit = [];
            foreach (var (helper, spot) in cones)
            {
                helper?.Cast(Actions.EarthShaker(hit));
                world.Events.Add(1.45f, () => Hazards.EarthshakerPuddle(spot));
            }
        });
    }

    public const float TowerCastSeconds = 8f;
    private const float TowerRadius = 3f;

    // Eight seconds in which every circle must get someone; an empty one hits the whole party.
    public void Towers(float at, Func<IReadOnlyList<Vector3>> spots)
    {
        IReadOnlyList<Vector3> towers = [];
        world.Events.Add(at, () =>
        {
            towers = spots();
            foreach (var spot in towers) Hazards.HelperAt(spot)?.Cast(Actions.MegaflareTower, spot);
        });
        var empty = 0;
        world.Events.Add(at + TowerCastSeconds - 0.3f, () => empty = towers.Count(t => world.Party.Find.InsideCircle(t, TowerRadius).All(m => !m.IsAlive())));
        world.Events.Add(at + TowerCastSeconds + 1.1f, () =>
        {
            if (empty > 0) Hazards.HelperAt(Vector3.Zero)?.Cast(Actions.MegaflareStrike);
        });
    }

    // Tethers on two players that anyone can step into and take; they go off where their holders stand.
    public void TempestWings(float tethersAt, float castAt, float hitAt, IReadOnlyList<PartyRole> roles)
    {
        List<SimTether> tethers = [];
        world.Events.Add(tethersAt, () =>
        {
            foreach (var target in Living(roles)) tethers.Add(world.Tether(Bahamut, End.Passable(target, exclusive: true), TetherId.TempestWing));
        });
        world.Events.Add(castAt, () => Bahamut?.Cast(Actions.TempestWing));
        world.Events.Add(hitAt, () =>
        {
            foreach (var tether in tethers)
            {
                if (tether.B is { } holder && holder.IsAlive()) Hazards.HelperAt(holder.Position)?.Cast(Actions.TempestWingExplosion, holder);
                tether.Despawn();
            }
        });
    }

    public void Hypernova(float at, PartyRole role, SimEnemy? caster) => world.Events.Add(at, () =>
    {
        if (Living(role) is { } target) Hazards.Hypernova(caster, target);
    });
}
