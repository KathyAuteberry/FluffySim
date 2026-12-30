using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.FruNative.Pandora;

public class FruPandorasBoxAi : IScenarioAi
{
    public virtual string Name => "Mana – Nukemaru (tank LB3)";
    public virtual string Group => "Mana";
    public void Run(SimWorld world)
    {
        new AiManager(world, BotReaction.Read).Move(0f, () => AiMove.Create(
            new(0, -6), new(1, 6), new(-1, 7), new(1, 7),
            new(-1, 8), new(1, 8), new(-1, 9), new(1, 9)).NaturalOrder(), jitter: 0f, arrivalTime: 4f);
        world.Events.Add(FruPandorasBoxScenario.BotLimitBreakAt, () =>
        {
            var role = world.Party.PlayerRole.IsTank() ? world.Party.PlayerRole : PartyRole.MainTank;
            world.Party.UseLimitBreak(role);
        });
    }
}

public sealed class FruPandorasBoxElementalAi : FruPandorasBoxAi
{
    public override string Name => "Elemental – Evansith (tank LB3)";
    public override string Group => "Elemental";
}
