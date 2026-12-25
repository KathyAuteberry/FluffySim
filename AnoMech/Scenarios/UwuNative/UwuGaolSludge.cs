using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Uwu;
using static AnoMech.Core.Game.Planar;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.UwuNative;

// The sludge a gaol leaves when it explodes. Each tick Titan spends in one charges him; the fourth
// charge wakes him. A player inside holds Sludge until they step out, and its next tick kills.
public sealed class UwuGaolSludge(SimWorld world, UwuNativeUtils utils, SimEnemy? titan)
{
    public const float ArmsAfter = 1.9f;
    public const float Tick = 3f;
    public const float FadesAfter = 14.8f;
    private const float DespawnsAfter = 18f;
    // UNVERIFIED: retail charges Titan with his centre up to 9.2y away (4.55y hitbox) and not at
    // 11.2y, and catches a player's centre at 4.4y and not at 5.9y.
    public const float Radius = 5f;
    // Keeps the bots' jitter out of it.
    private const float BotsKeepOut = Radius + 0.5f;

    private sealed class Puddle(SimEventObject? model, Vector2 centre, float age, IObstacle obstacle)
    {
        public SimEventObject? Model { get; } = model;
        public Vector2 Centre { get; } = centre;
        public IObstacle Obstacle { get; } = obstacle;
        public float Age { get; set; } = age;
        public bool Faded { get; set; }
        public bool Harmful => Age >= ArmsAfter && !Faded;
    }

    private readonly List<Puddle> puddles = [];
    private readonly Dictionary<PartyRole, float> untilTick = [];
    private readonly Rng rng = world.Stream("uwu-sludge-ticks");
    private float titanInside;

    // Seconds the party still has to leave sludge it would never have started in.
    public float SparesPartyFor { get; set; }

    public void Add(Vector3 at, float age = 0f) => puddles.Add(new(UwuSpawn.Puddle(world, EObjId.GaolSludge, at), Flat(at), age,
        world.Obstacles.Add(new CircleObstacle(Flat(at), BotsKeepOut))));

    public void Advance(float delta)
    {
        SparesPartyFor -= delta;
        foreach (var puddle in puddles)
        {
            puddle.Age += delta;
            if (puddle.Age >= FadesAfter && !puddle.Faded) Fade(puddle);
            if (puddle.Age >= DespawnsAfter) puddle.Model?.Despawn();
        }
        puddles.RemoveAll(p => p.Age >= DespawnsAfter);

        ChargeTitan(delta);
        foreach (var (role, member) in world.Party.FilledSlots().Where(s => s.member.IsAlive()).ToList())
            HurtWhoeverStandsInside(role, member, delta);
    }

    private void Fade(Puddle puddle)
    {
        puddle.Faded = true;
        puddle.Model?.DirectorEObjMod(7);
        world.Obstacles.Remove(puddle.Obstacle);
    }

    private void ChargeTitan(float delta)
    {
        // UNVERIFIED: leaving restarts the tick and keeps the charges.
        titanInside = titan != null && Reaches(titan, titan.HitboxRadius) ? titanInside + delta : 0f;
        if (titanInside < Tick) return;
        titanInside -= Tick;
        utils.Charge(titan);
    }

    private void HurtWhoeverStandsInside(PartyRole role, SimCharacter member, float delta)
    {
        if (SparesPartyFor > 0f || !Reaches(member, 0f))
        {
            if (untilTick.Remove(role)) member.RemoveStatus(StatusId.Sludge);
            return;
        }
        if (!untilTick.TryGetValue(role, out var left))
        {
            left = rng.NextSingle() * Tick;
            member.AddStatus(StatusId.Sludge);
        }
        left -= delta;
        if (left <= 0f)
        {
            left += Tick;
            if (!Invulnerable(member)) member.DieOfStatus(StatusId.Sludge, "stood in the puddle of an exploded gaol");
        }
        untilTick[role] = left;
    }

    private bool Reaches(SimCharacter character, float hitbox)
        => puddles.Any(p => p.Harmful && Vector2.Distance(Flat(character.Position), p.Centre) <= Radius + hitbox);

    private static bool Invulnerable(SimCharacter member)
        => Mitigation.Effective(member.ActiveStatusSnapshot.Select(s => s.StatusId), DamageType.Typeless) >= 1f;
}
