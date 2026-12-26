using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.GoldenBahamut.UcobGoldenBahamutScenario;
using Huddle = AnoMech.Scenarios.UcobNative.UcobGoldenBahamutGroup;

namespace AnoMech.Scenarios.UcobNative.GoldenBahamut;

public sealed class UcobGoldenBahamutAi : IScenarioAi<UcobGoldenBahamutState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private const float ReactsAfter = 0.3f;
    private const float AfterTheLastEruption = 0.7f;
    private const float AkhMornGap = 9f;
    private const float FarEnoughOut = 10f;

    private static readonly Vector2 SouthOfTheBoss = new(0f, 8.75f);
    private static readonly Vector2 NorthOfTheBoss = new(0f, -3f);

    private SimWorld world = null!;
    private AiManager ai = null!;
    private UcobGoldenBahamutState state = null!;

    public void Run(UcobGoldenBahamutState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);
        HuddleUnderTheBoss(0f, MornAfahAt[0] + MornAfahHitsAfter);
        TanksShareTheFirstAkhMornSouthOfTheBoss();
        foreach (var set in state.Exaflares) Huddle.DodgeTogether(world, ai, set);
        for (var i = 1; i < MornAfahAt.Length; i++) StackForMornAfahWhereTheHuddleStands(i);
        for (var i = 1; i < AkhMornAt.Length; i++) LeaveTheAkhMornTanksAlone(i);
    }

    private void HuddleUnderTheBoss(float at, float deadline)
        => ai.Move(at, () => Huddle.At(Huddle.UnderTheBoss), deadline: deadline);

    private void TanksShareTheFirstAkhMornSouthOfTheBoss()
    {
        var at = MornAfahAt[0] + MornAfahHitsAfter + ReactsAfter;
        ai.Move(at, () => AiMove.ByRole(PerRole.All.Select(r => (r, (r.IsTank() ? SouthOfTheBoss : NorthOfTheBoss) + Huddle.Offset(r))).ToArray()),
            deadline: AkhMornAt[0] + AkhMornSecondHitAfter - 2f);
        HuddleUnderTheBoss(AkhMornLastHit(0) + ReactsAfter, state.Exaflares[0].FirstTelegraphAt);
    }

    private float LastEruptionBefore(float time)
        => state.Exaflares.Select(e => e.LastHitAt).Where(t => t < time + 2f).DefaultIfEmpty(0f).Max() + AfterTheLastEruption;

    private void StackForMornAfahWhereTheHuddleStands(int index)
    {
        var at = MathF.Max(MornAfahAt[index] + ReactsAfter, LastEruptionBefore(MornAfahAt[index]));
        ai.Move(at, () =>
        {
            var centre = Huddle.Centre(world);
            return Huddle.At(new Vector2(centre.X, centre.Z));
        }, deadline: MornAfahAt[index] + MornAfahHitsAfter);
    }

    // The tanks taking it stay put and the rest walk 9y off, outward from the centre, or the tanks walk
    // inward when the huddle is already near the edge.
    private void LeaveTheAkhMornTanksAlone(int index)
    {
        var at = MathF.Max(MornAfahAt.Where(t => t < AkhMornAt[index]).Max() + MornAfahHitsAfter, LastEruptionBefore(AkhMornAt[index])) + ReactsAfter;
        var takers = AkhMornShared(index) ? new[] { MainTank, OffTank } : [HolderAt(AkhMornAt[index])];
        ai.Move(at, () =>
        {
            var centre = Huddle.Centre(world);
            var huddle = new Vector2(centre.X, centre.Z);
            var outward = huddle.Length() > 2f ? Vector2.Normalize(huddle) : new Vector2(0f, -1f);
            var nearTheEdge = huddle.Length() >= FarEnoughOut;
            var tanks = nearTheEdge ? huddle - outward * AkhMornGap : huddle;
            var party = nearTheEdge ? huddle : huddle + outward * AkhMornGap;
            return AiMove.ByRole(PerRole.All.Select(r => (r, (takers.Contains(r) ? tanks : party) + Huddle.Offset(r))).ToArray());
        }, deadline: AkhMornAt[index] + AkhMornSecondHitAfter - 2f);
        HuddleUnderTheBoss(AkhMornLastHit(index) + ReactsAfter, MornAfahAt.Concat(state.Exaflares.Select(e => e.FirstTelegraphAt)).Where(t => t > AkhMornAt[index]).DefaultIfEmpty(EndsAt).Min());
    }
}
