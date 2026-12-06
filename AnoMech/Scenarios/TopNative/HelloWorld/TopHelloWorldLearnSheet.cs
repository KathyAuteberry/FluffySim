using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.TopNative.HelloWorld.TopHelloWorldScenario;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Scenarios.TopNative.HelloWorld;

public static class TopHelloWorldLearnSheet
{
    private static readonly string[] Columns = ["Loop", "Your role", "Means"];

    public static LearnSheet Build(TopHelloWorldState state, PartyRole role)
        => new(Columns, Enumerable.Range(0, TopHelloWorldState.Loops).Select(loop => Row(state, role, loop)).ToList());

    private static LearnSheetRow Row(TopHelloWorldState state, PartyRole role, int loop)
    {
        var givenAt = loop == 0 ? BugsAt : ResolveTime(loop - 1);
        var (status, name, means) = state.RoleOf(role, loop) switch
        {
            HelloRole.Overflow => (StatusId.OverflowCodeSmell, "Overflow", "A defamation on you: far from everyone"),
            HelloRole.Synchronization => (StatusId.SynchronizationCodeSmell, "Synchronization", "A stack on you: share it with your pair"),
            HelloRole.Local => (StatusId.LocalCodeSmell, "Local tether", "After the loop, break it by walking close to your partner"),
            _ => (StatusId.RemoteCodeSmell, "Remote tether", "After the loop, break it by moving far from your partner"),
        };
        return new LearnSheetRow(givenAt, ResolveTime(loop), status, [$"Loop {loop + 1}", name, means]);
    }
}
