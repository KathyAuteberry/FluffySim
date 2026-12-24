using System;
using System.Numerics;
using System.Linq;
using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Scenarios.DsrNative.Sanctity2;

public sealed class DsrSanctity2Ai : IScenarioAi<DsrSanctity2State>, ILearnTexts
{
    public string Name => "Elemental – Cardinal pairs";
    public string Group => "Elemental";
    private static bool TakesSideTower(DsrSanctity2State state, PartyRole role)
        => state.FirstTowers[(int)role] < 12 && state.FirstTowers[(int)role]%3 != 1;

    internal static IReadOnlyList<Vector3> FirstTowerRoute(DsrSanctity2State state, PartyRole role)
    {
        var start = state.PairPosition(role);
        var end = state.FirstPosition(role);
        var control = Vector3.Normalize(start)*23f;
        return Enumerable.Range(0,9).Select(i =>
        {
            var t = i/8f;
            return (1-t)*(1-t)*start+2*(1-t)*t*control+t*t*end;
        }).ToArray();
    }

    internal static float MeteorSweep(DsrSanctity2State state, PartyRole role)
    {
        var other = state.Targets.Single(r => r != role);
        var start = state.FirstPosition(role);
        var end = state.FirstPosition(other);
        var angle = MathF.Atan2(end.X,-end.Z)-MathF.Atan2(start.X,-start.Z);
        return (angle+2*MathF.PI)%(2*MathF.PI);
    }

    internal static Vector3 MeteorPosition(DsrSanctity2State state, PartyRole role, int drop)
    {
        if (!state.IsMeteor(role) || drop is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(drop));
        var first = state.FirstPosition(role);
        var start = MathF.Atan2(first.X,-first.Z);
        var sweep = MathF.Min(162*MathF.PI/180,MeteorSweep(state,role)-16*MathF.PI/180);
        return DsrSanctity2State.Direction(start+sweep*drop/6)*19.8f;
    }

    internal static IReadOnlyList<Vector3> MeteorLeg(DsrSanctity2State state, PartyRole role, int drop)
    {
        var start = MeteorPosition(state,role,drop-1);
        var end = MeteorPosition(state,role,drop);
        var angle = MathF.Atan2(start.X,-start.Z);
        var sweep = MathF.Atan2(start.Z*end.X-start.X*end.Z,Vector3.Dot(start,end));
        sweep = MathF.Abs(sweep);
        var weave = MeteorSweep(state,role) < MathF.PI-.001f;
        return Enumerable.Range(0,17).Select(i =>
        {
            var t = i/16f;
            var heading = angle+sweep*t;
            var innerRim = 18.7f-1.1f*MathF.Cos(4*heading);
            var dodge = MathF.Sin(2*MathF.PI*t);
            var radius = weave ? 19.8f-MathF.Min(1.2f,19.8f-innerRim)*dodge*dodge : 19.8f;
            return DsrSanctity2State.Direction(heading)*radius;
        }).ToArray();
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TakeBaseQuadrants"] = "Take your base quadrant: {where}",
        ["PairUp"] = "Pair up: {where}",
        ["SwapCallsInTheMiddle"] = "Read the debuffs and towers: {where}",
        ["BackToYourPair"] = "Back to your pair: {where}",
        ["HeadForTheFirstTowers"] = "Head for your first tower: {where}",
        ["CurveIntoTheSideTower"] = "Curve round into your side tower: {where}",
        ["TakeTheFirstTowers"] = "Soak your first tower: {where}",
        ["SpreadForMeteorsAndKnockback"] = "Meteors to the rim, knockback takers to their spots: {where}",
        ["CarryTheMeteorRound"] = "Carry your meteor round the rim: {where}",
        ["WalkTheRimBehindTheMeteors"] = "Walk the rim behind the meteors: {where}",
        ["TakeTheSecondTowers"] = "Take your second tower: {where}",
        ["MeteorsTakeTheSecondTowers"] = "Take your second tower: {where}",
        ["KnockbackTakersTakeTheSecondTowers"] = "Ride the knockback into your second tower: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "HeadForTheFirstTowers" or "MeteorsTakeTheSecondTowers" => 0.6f,
        "BackToYourPair" or "SpreadForMeteorsAndKnockback" or "CarryTheMeteorRound" or "TakeTheFirstTowers" or "WalkTheRimBehindTheMeteors" => 0.5f,
        "CurveIntoTheSideTower" => 0.4f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private DsrSanctity2State state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(DsrSanctity2State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world);
        var player = world.Party.PlayerRole;

        ai.Order(.1f, 1.65f, () => TakeBaseQuadrants());
        ai.Order(1.6f, 3.75f, () => PairUp());
        ai.Order(3.7f, 5.95f, () => SwapCallsInTheMiddle());
        ai.Order(5.9f, 8.1f, () => BackToYourPair());
        ai.Order(8.05f, TakesSideTower(state, player) ? 12f : 9.75f, () => HeadForTheFirstTowers());
        foreach (var role in DsrSanctity2State.Roles.Where(r => TakesSideTower(state,r)))
        {
            var route = FirstTowerRoute(state,role);
            var departure = 8.05f;
            for (var i = 1; i < route.Count; ++i)
            {
                var destination = route[i];
                ai.Order(departure, 12f, () => CurveIntoTheSideTower(role, destination));
                departure += Vector3.Distance(route[i-1],destination)/6f;
            }
        }
        ai.Order(9.8f, 12f, () => TakeTheFirstTowers());
        ai.Order(11.85f, 13.4f, () => SpreadForMeteorsAndKnockback());
        for (var step = 1; step <= 6; ++step)
        {
            var fraction = step/6f;
            ai.Order(12.3f+step*.8f, 18.5f, () => WalkTheRimBehindTheMeteors(fraction));
        }
        ai.Order(DsrSanctity2Timing.PuddleSafe+.05f, DsrSanctity2Timing.SecondTowers-.1f, () => TakeTheSecondTowers());
        world.Events.Add(11.8f, () => { foreach (var role in state.Targets) (world.Party.Get(role) as ISimPartyMember)?.UseSprint(10); });
        for (var i = 1; i < 7; ++i)
        {
            var drop = i;
            foreach (var role in state.Targets)
            {
                var route = MeteorLeg(state,role,drop);
                var departure = DsrSanctity2Timing.Meteor(i-1)-DsrSanctity2Timing.MeteorSpawnLead+.08f;
                for (var node = 1; node < route.Count; ++node)
                {
                    var destination = route[node];
                    ai.Order(departure, DsrSanctity2Timing.Meteor(drop), () => CarryTheMeteorRound(role, destination));
                    departure += Vector3.Distance(route[node-1],destination)/7.8f;
                }
            }
        }
        world.Events.Add(21.5f, EmulateKnockbackImmunityForBots);
        if (world.Guidance is not null && !state.TakesKnockback(player))
            ai.UseAction(21.5f, player, KnockbackImmunity.ActionId);
        ai.Order(DsrSanctity2Timing.Meteor(6)-DsrSanctity2Timing.MeteorSpawnLead+.08f, DsrSanctity2Timing.SecondTowers-.1f, () => MeteorsTakeTheSecondTowers());
        ai.Order(23f, DsrSanctity2Timing.SecondTowers-.1f, () => KnockbackTakersTakeTheSecondTowers());
    }

    private void TakeBaseQuadrants() => Each(role => Move(role,DsrSanctity2State.Direction(DsrSanctity2State.BaseQuadrants[(int)role]*MathF.PI/2)*10,reaction:BotReaction.Tight));
    private void PairUp() => Each(role => Move(role,state.PairPosition(role),3.4f,reaction:BotReaction.Prepared));
    private void SwapCallsInTheMiddle() => Each(role => Move(role,state.CommunicationPosition(role),reaction:BotReaction.Prepared));
    private void BackToYourPair() => Each(role => Move(role,state.PairPosition(role),7.5f,reaction:BotReaction.Prepared));

    private void HeadForTheFirstTowers()
    {
        foreach (var role in DsrSanctity2State.Roles.Where(r => !TakesSideTower(state,r)))
            Move(role, state.TakesKnockback(role) ? Vector3.Zero : DsrSanctity2State.Direction(state.Quadrant(role)*MathF.PI/2)*18f, 9.75f, 8.05f);
    }

    private void CurveIntoTheSideTower(PartyRole role, Vector3 destination) => Move(role, destination);

    private void TakeTheFirstTowers()
    {
        foreach (var role in DsrSanctity2State.Roles.Where(r => !TakesSideTower(state,r))) Move(role,state.FirstPosition(role),11.7f,reaction:BotReaction.Prepared);
    }

    private void SpreadForMeteorsAndKnockback()
    {
        foreach (var role in state.Targets) Move(role,Vector3.Normalize(state.FirstPosition(role))*19.8f);
        foreach (var role in DsrSanctity2State.Roles.Where(r => !state.IsMeteor(r)))
            Move(role,state.TakesKnockback(role) ? state.KnockbackPosition(role) : Vector3.Normalize(state.FirstPosition(role))*19.8f);
        foreach (var role in state.Targets) Move(role,MeteorPosition(state,role,0));
    }

    private void WalkTheRimBehindTheMeteors(float fraction)
    {
        foreach (var role in DsrSanctity2State.Roles.Where(r => !state.IsMeteor(r) && !state.TakesKnockback(r)))
            Move(role,Vector3.Normalize(Vector3.Lerp(state.FirstPosition(role),state.FinalPosition(role),fraction))*19.8f);
    }

    private void TakeTheSecondTowers()
    {
        foreach (var role in DsrSanctity2State.Roles.Where(r => !state.IsMeteor(r) && !state.TakesKnockback(r))) Move(role,state.FinalPosition(role),DsrSanctity2Timing.SecondTowers-.5f,reaction:BotReaction.Prepared);
    }

    private void CarryTheMeteorRound(PartyRole role, Vector3 destination) => Move(role, destination);

    private void EmulateKnockbackImmunityForBots()
    {
        foreach (var role in DsrSanctity2State.Roles.Where(r => !state.TakesKnockback(r)))
        {
            var member = world.Party.Get(role);
            if (member is null || !world.Party.IsBotDriven(member)) continue;
            var caster = role is PartyRole.RegenHealer or PartyRole.ShieldHealer or PartyRole.CasterDps;
            if (member is SimNpc npc) npc.PlayAction(caster ? 7559u : 7548u); member?.AddStatus(caster ? (ushort)160 : (ushort)1209,6);
        }
    }

    private void MeteorsTakeTheSecondTowers() { foreach (var role in state.Targets) Move(role,state.FinalPosition(role)); }
    private void KnockbackTakersTakeTheSecondTowers() { foreach (var role in DsrSanctity2State.Roles.Where(state.TakesKnockback)) Move(role,state.FinalPosition(role),reaction:BotReaction.Prepared); }

    private static void Each(Action<PartyRole> action) { foreach (var role in DsrSanctity2State.Roles) action(role); }

    private void Move(PartyRole role, Vector3 position, float? deadline=null, float? leaveBy=null, BotReaction reaction=default)
    { var member=world.Party.Get(role); world.BotMovement.Move(member,position,deadline,member?.HasStatus(50) == true ? 7.8f : 6f,leaveBy:leaveBy,reaction:reaction); }
}
