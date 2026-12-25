using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.UwuNative;

// The sludge a gaol leaves when it explodes. Each tick Titan spends in one charges him; the fourth
// charge wakes him.
public sealed class UwuGaolSludge(SimWorld world, UwuNativeUtils utils, SimEnemy? titan)
{
    public const float ArmsAfter = 1.9f;
    public const float Tick = 3f;
    public const float LastsFor = 18f;
    // UNVERIFIED: with Titan's hitbox this reaches 9.55y from his centre. Retail charges him at 9.2y
    // and not at 11.2y.
    private const float Radius = 5f;

    private sealed class Puddle(SimEventObject? model, Vector2 centre, float age)
    {
        public SimEventObject? Model { get; } = model;
        public Vector2 Centre { get; } = centre;
        public float Age { get; set; } = age;
    }

    private readonly List<Puddle> puddles = [];
    private float titanInside;

    public void Add(Vector3 at, float age = 0f) => puddles.Add(new(UwuSpawn.Puddle(world, EObjId.GaolSludge, at), Flat(at), age));

    public void Advance(float delta)
    {
        foreach (var puddle in puddles) puddle.Age += delta;
        foreach (var gone in puddles.Where(p => p.Age >= LastsFor)) gone.Model?.Despawn();
        puddles.RemoveAll(p => p.Age >= LastsFor);

        // UNVERIFIED: leaving restarts the tick and keeps the charges.
        titanInside = puddles.Any(ReachesTitan) ? titanInside + delta : 0f;
        if (titanInside < Tick) return;
        titanInside -= Tick;
        utils.Charge(titan);
    }

    private bool ReachesTitan(Puddle puddle)
        => titan != null && puddle.Age >= ArmsAfter && Vector2.Distance(Flat(titan.Position), puddle.Centre) <= Radius + titan.HitboxRadius;

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
