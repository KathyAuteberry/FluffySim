using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.DmuNative.Orchestra;

public sealed class DmuOrchestraAi : IScenarioAi<DmuOrchestraState>
{
    public string Name => "Mana – Ring, then north edge";
    public string Group => "Mana";

    public void Run(DmuOrchestraState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, SpreadOnTheRing, arrivalTime: DmuOrchestraScenario.FirstWave - 0.5f);
        world.Events.Add(DmuOrchestraScenario.SecondWave + 0.5f, () => BotActions.UseInvulnerability(world, state.InvulnTank));
        ai.Move(DmuOrchestraScenario.FirstWave + 0.4f, TanksShareChaoticFlare, arrivalTime: DmuOrchestraScenario.SecondWave - 0.5f);
        ai.Move(DmuOrchestraScenario.SecondWave + 0.1f, () => DiffusionTankNorthPartySouth(state), sprint: true,
            arrivalTime: DmuOrchestraScenario.FinalWave - 0.4f);
        ai.Move(DmuOrchestraScenario.FinalWave + 0.3f, RoleStacks, arrivalTime: DmuOrchestraScenario.FirstTell + 0.6f);
    }

    private static Vector2 OnRing(float bearingDegrees, float radius)
    {
        var b = bearingDegrees * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(b), -radius * MathF.Cos(b));
    }

    private static IAiMove SpreadOnTheRing() => AiMove.Create(
        OnRing(-22f, 9.5f), OnRing(22f, 9.5f),
        OnRing(290f, 11f), OnRing(250f, 11f),
        OnRing(210f, 11f), OnRing(150f, 11f), OnRing(110f, 11f), OnRing(70f, 11f)).NaturalOrder();

    private static IAiMove TanksShareChaoticFlare()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = OnRing(-3f, 9f);
        coords[(int)PartyRole.OffTank] = OnRing(3f, 9f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove DiffusionTankNorthPartySouth(DmuOrchestraState state)
    {
        var coords = new Vector2?[8];
        coords[(int)state.DiffusionTank] = OnRing(0f, 18.5f);
        coords[(int)state.InvulnTank] = OnRing(0f, 5f);
        float[] south = [215f, 200f, 185f, 170f, 155f, 145f];
        for (var slot = 2; slot < 8; slot++) coords[slot] = OnRing(south[slot - 2], 13.5f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove RoleStacks() =>
        AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)DmuFellForces.RoleStack((PartyRole)slot, slot)).ToArray()).NaturalOrder();
}
