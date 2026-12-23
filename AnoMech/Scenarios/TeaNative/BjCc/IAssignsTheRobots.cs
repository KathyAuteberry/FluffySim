using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.TeaNative.BjCc;

// A strat that says which tank holds each robot. Without it the MT has Brute Justice and the OT Cruise Chaser.
public interface IAssignsTheRobots
{
    PartyRole TankFor(Robot robot);
}
