using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.UcobNative.Exaflares;

public sealed class UcobExaflaresAi : IScenarioAi<UcobExaflaresState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    public void Run(UcobExaflaresState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0f, () => UcobGoldenBahamutGroup.At(UcobGoldenBahamutGroup.UnderTheBoss), deadline: state.Set.FirstTelegraphAt);
        UcobGoldenBahamutGroup.DodgeTogether(world, ai, state.Set);
    }
}
