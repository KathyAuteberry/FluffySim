using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.FruNative.Pandora;

public class FruPandoraSequenceAi : IScenarioAi
{
    public virtual string Name => "Mana – Nukemaru";
    public virtual string Group => "Mana";
}

public sealed class FruPandoraSequenceElementalAi : FruPandoraSequenceAi
{
    public override string Name => "Elemental – Evansith";
    public override string Group => "Elemental";
}
