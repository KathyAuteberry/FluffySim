using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using Mana = AnoMech.Scenarios.FruNative.FallOfFaith.FruFallOfFaithAi;

namespace AnoMech.Scenarios.FruNative.FallOfFaith;

// Kanabin (YesF3): the Mana layout laid along the north-south axis. The same priority congas down
// the west side, prey 1 and 3 go north and 2 and 4 south, and in each group the north-most player
// baits lightning west, the south-most east.
public sealed class FruFallOfFaithElementalAi : IScenarioAi<FruFallOfFaithState>
{
    public string Name => "Elemental – Kanabin (north-to-south conga)";
    public string Group => "Elemental";

    private static Vector3 NorthSouth(Vector3 mana) => new(mana.Z, 0, mana.X);
    public static Vector3 Conga(PartyRole role) => new(-5f, 0, (Array.IndexOf(Mana.Priority, role) - 3.5f) * 2.3f);
    public static Vector3 Holder(int side) => NorthSouth(Mana.Holder(side));
    public static Vector3 Position(FruFallOfFaithState state, PartyRole role, int wave) => NorthSouth(Mana.Position(state, role, wave));

    public void Run(FruFallOfFaithState state, SimWorld world)
    {
        void Move(PartyRole role, Vector3 position) => world.BotMovement.Move(world.Party.Get(role), position);
        world.Events.Add(0, () => { foreach (var role in Mana.Priority) Move(role, Conga(role)); });
        for (var i = 0; i < 4; i++)
        {
            var order = i;
            world.Events.Add(FruFallOfFaithTiming.Reveal[i] + .02f, () =>
                Move(state.Targets[order], Holder(order % 2) + (order < 2 ? Vector3.Zero : new Vector3(0, 0, order % 2 == 0 ? -2 : 2))));
        }
        world.Events.Add(FruFallOfFaithTiming.Reveal[3] + .1f, () =>
        {
            foreach (var role in Mana.Priority) Move(role, Position(state, role, Mana.Side(state, role)));
        });
        world.Events.Add(FruFallOfFaithTiming.Swap[0], () => { foreach (var role in Mana.GroupRoles(state, 0)) Move(role, Position(state, role, 2)); });
        world.Events.Add(FruFallOfFaithTiming.Swap[1], () => { foreach (var role in Mana.GroupRoles(state, 1)) Move(role, Position(state, role, 3)); });
    }
}
