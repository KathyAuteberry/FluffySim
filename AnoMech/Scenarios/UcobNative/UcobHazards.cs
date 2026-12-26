using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative;

// What the fight leaves lying on the floor, and the helpers that cast onto it.
public sealed class UcobHazards(SimWorld world, int helperCount, bool meteors = false)
{
    // Twisters are placed where their four players stood just after Twintania's hit. They are
    // invisible for a moment after that, and go off under anyone who touches them from then on.
    public const float TwisterSnapshotAfterHit = 0.04f;
    public const float TwisterAppearsAfterSnapshot = 0.38f;
    public const float TwisterArmsAfterSnapshot = 0.67f;
    private const float TwisterTriggerRadius = 1.2f;
    private const float TwisterLifetime = 6f;
    public const int TwisterCount = 4;

    public const float LiquidHellRadius = 6f;
    public const float LiquidHellPuddleAfter = 1.2f;
    public const float HypernovaRadius = 5f;
    private const float PuddleLifetime = 12f;
    private const float EarthshakerLifetime = 9f;
    private const float EarthshakerRadius = 5f;
    private const float SalvationRadius = 1f;
    // Puddle damage is not tracked as HP: leave quickly and live, stay and die.
    private const float PuddleGrace = 0.6f;
    private const float PuddleInterval = 1f;
    private const int PuddleLethalTicks = 2;

    private static readonly uint[] TwisterArgs = [0x430003, 0x420003, 0x410003, 0x400003];

    private const float PillarRadius = 3.4f;
    private const float PillarSolidAfter = 1.2f;

    private sealed record Puddle(Vector3 Position, float Radius, float Until, uint ActionId, PeriodicExposure<SimCharacter> Exposure);
    private sealed record Twister(Vector3 Position, SimEventObject? Object, float ArmsAt, float Until);
    private sealed record Salvation(Vector3 Position, SimEventObject? Object, float Until);

    private const int MeteorHelperCount = 4;

    private readonly SimEnemy?[] helpers = UcobNativeSpawn.Helpers(world, helperCount);
    private readonly SimEnemy?[] meteorHelpers = UcobNativeSpawn.MeteorHelpers(world, meteors ? MeteorHelperCount : 0);
    private readonly List<Puddle> puddles = [];
    private readonly List<Twister> twisters = [];
    private readonly List<Salvation> salvations = [];
    private readonly List<SimEventObject?> neurolinks = [];
    private readonly List<Vector3> neurolinkSpots = [];
    private bool pillar;
    private int nextHelper;
    private int nextMeteorHelper;
    private int nextTwisterArg;

    public IReadOnlyList<Vector3> Neurolinks => neurolinkSpots;
    public IReadOnlyList<Vector3> SalvationPuddles => salvations.Select(s => s.Position).ToList();

    public SimEnemy? HelperAt(Vector3 position, float rotation = 0f)
    {
        for (var tries = 0; tries < helpers.Length; tries++)
        {
            var helper = helpers[nextHelper++ % helpers.Length];
            if (helper is null || helper.IsCasting) continue;
            helper.SetPosition(new Placement(position with { Y = 0f }, rotation));
            return helper;
        }
        DiagnosticLog.Info("[UcobHazards] every helper is still casting.");
        return null;
    }

    public void MeteorStream(SimCharacter target)
    {
        var helper = meteorHelpers[nextMeteorHelper++ % meteorHelpers.Length];
        helper?.SetPosition(new Placement(target.Position with { Y = 0f }, 0f));
        helper?.Cast(Actions.MeteorStream, target);
    }

    public SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } m && m.IsAlive() ? m : null;

    public IEnumerable<SimCharacter> FirstLiving(IEnumerable<PartyRole> order, int count)
        => order.Select(Living).OfType<SimCharacter>().Take(count);

    public void Twisters(float hitAt, IReadOnlyList<PartyRole> order) => world.Events.Add(hitAt + TwisterSnapshotAfterHit, () =>
    {
        foreach (var victim in FirstLiving(order, TwisterCount).ToList())
        {
            var spot = victim.Position with { Y = 0f };
            var armsAt = world.Events.Elapsed + TwisterArmsAfterSnapshot;
            world.Events.Add(TwisterAppearsAfterSnapshot, () =>
            {
                var arg = TwisterArgs[nextTwisterArg++ % TwisterArgs.Length];
                var shown = UcobNativeSpawn.GroundObject(world, EObjId.Twister, spot, arg, state: 4);
                twisters.Add(new Twister(spot, shown, armsAt, world.Events.Elapsed + TwisterLifetime));
            });
        }
    });

    public void LiquidHell(SimEnemy? caster, Vector3 at)
    {
        at = at with { Y = 0f };
        caster?.Cast(Actions.LiquidHell, at);
        world.Events.Add(LiquidHellPuddleAfter, () => AddPuddle(at, EObjId.LiquidHell, LiquidHellRadius, PuddleLifetime, ActionId.LiquidHell));
    }

    public void Hypernova(SimEnemy? caster, SimCharacter target)
    {
        var at = target.Position with { Y = 0f };
        caster?.Cast(Actions.Hypernova, target);
        world.Events.Add(1.2f, () => AddPuddle(at, EObjId.Hypernova, HypernovaRadius, PuddleLifetime, ActionId.Hypernova));
    }

    public void EarthshakerPuddle(Vector3 at)
        => AddPuddle(at with { Y = 0f }, EObjId.Earthshaker, EarthshakerRadius, EarthshakerLifetime, ActionId.EarthShaker);

    private void AddPuddle(Vector3 at, uint eObjId, float radius, float lifetime, uint actionId)
    {
        UcobNativeSpawn.GroundObject(world, eObjId, at, lifetime: lifetime);
        puddles.Add(new Puddle(at, radius, world.Events.Elapsed + lifetime, actionId, new(PuddleGrace, PuddleInterval)));
    }

    public void WingsOfSalvation(SimEnemy? caster, Vector3 at)
    {
        at = at with { Y = 0f };
        caster?.Cast(Actions.WingsOfSalvation, at);
        world.Events.Add(4.0f, () => salvations.Add(new Salvation(at,
            UcobNativeSpawn.GroundObject(world, EObjId.Salvation, at), world.Events.Elapsed + 8f)));
    }

    public void Doom(SimCharacter target, float seconds)
    {
        var doom = target.AddStatus(StatusId.Doom, seconds);
        world.Events.Add(seconds - 0.05f, () =>
        {
            if (target.IsAlive() && doom is { IsActive: true }) target.Die(ActionId.Deathstorm, "Doom was not cleansed");
        });
    }

    // The three Twintania leaves behind, where the strategy has her pushed.
    public void AddAllNeurolinks()
    {
        foreach (var spot in UcobNativeConstants.Geometry.NeurolinkTriangle) AddNeurolink(spot);
    }

    public void AddNeurolink(Vector3 at)
    {
        neurolinks.Add(UcobNativeSpawn.GroundObject(world, EObjId.Neurolink, at, 0x550003));
        neurolinkSpots.Add(at with { Y = 0f });
    }

    // The Heavensfall pillar stays lethal to touch until it collapses.
    public void Pillar(float hitAt)
    {
        world.Events.Add(hitAt + PillarSolidAfter, () => pillar = true);
        world.Events.Add(hitAt + UcobNativeZone.PillarGoneAfter, () => pillar = false);
    }

    public bool InNeurolink(SimCharacter member)
        => neurolinkSpots.Any(l => Flat(l, member.Position) <= Geometry.NeurolinkRadius);

    public static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(Planar.Flat(a), Planar.Flat(b));

    public void Tick()
    {
        if (!world.Map.IsInInstance) return;
        var now = world.Events.Elapsed;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
        {
            TrackNeurolink(member);
            TouchSalvation(member);
            TouchTwister(member, now);
            if (pillar && Flat(member.Position, Vector3.Zero) < PillarRadius)
                member.Die(ActionId.Heavensfall, "touched the pillar");
            foreach (var puddle in puddles)
            {
                var inside = now < puddle.Until && Flat(member.Position, puddle.Position) <= puddle.Radius;
                if (puddle.Exposure.Advance(member, inside, now) >= PuddleLethalTicks && member.IsAlive())
                    member.Die(puddle.ActionId, "stood in the puddle");
            }
        }
        puddles.RemoveAll(p => now >= p.Until);
        foreach (var gone in twisters.Where(t => now >= t.Until).ToList()) Remove(gone);
        foreach (var gone in salvations.Where(s => now >= s.Until).ToList()) Remove(gone);
    }

    private void TrackNeurolink(SimCharacter member)
    {
        var inside = InNeurolink(member);
        var has = member.HasStatus(StatusId.Neurolink);
        if (inside && !has) member.AddStatus(StatusId.Neurolink);
        else if (!inside && has) member.RemoveStatus(StatusId.Neurolink);
    }

    private void TouchSalvation(SimCharacter member)
    {
        if (!member.HasStatus(StatusId.Doom)) return;
        if (salvations.FirstOrDefault(s => Flat(s.Position, member.Position) <= SalvationRadius) is not { } touched) return;
        member.RemoveStatus(StatusId.Doom);
        Remove(touched);
        DiagnosticLog.Info($"[UcobHazards] {(member as ISimPartyMember)?.Role} cleansed Doom.");
    }

    private void TouchTwister(SimCharacter member, float now)
    {
        if (twisters.FirstOrDefault(t => now >= t.ArmsAt && now < t.Until && Flat(t.Position, member.Position) <= TwisterTriggerRadius) is not { } touched) return;
        Remove(touched);
        HelperAt(touched.Position)?.Cast(Actions.TwisterExplosion(member));
    }

    private void Remove(Twister twister)
    {
        if (!twisters.Remove(twister)) return;
        twister.Object?.DirectorEObjMod(7);
        world.Events.Add(1f, () => twister.Object?.Despawn());
    }

    private void Remove(Salvation salvation)
    {
        if (!salvations.Remove(salvation)) return;
        salvation.Object?.Despawn();
    }
}
