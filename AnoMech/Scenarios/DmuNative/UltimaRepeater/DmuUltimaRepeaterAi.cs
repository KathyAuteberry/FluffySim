using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.DmuNative.UltimaRepeater;

public sealed class DmuUltimaRepeaterAi : IScenarioAi<DmuUltimaRepeaterState>
{
    public string Name => "Mana – Role stacks";
    public string Group => "Mana";

    public void Run(DmuUltimaRepeaterState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, GatherSouthOfKefka);
        ai.Move(DmuUltimaRepeaterScenario.CastAt + 6f, RoleStacks,
            arrivalTime: DmuUltimaRepeaterScenario.CastAt + DmuUltimaRepeaterScenario.FirstTellAfterCast);
    }

    private static IAiMove GatherSouthOfKefka() => AiMove.All(new Vector2(0f, 3f));

    private static IAiMove RoleStacks() =>
        AiMove.Create(Enumerable.Range(0, 8).Select(slot => (Vector2?)DmuFellForces.RoleStack((PartyRole)slot, slot)).ToArray()).NaturalOrder();
}
