using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.FruNative.FulgentBlade;

public class FruFulgentBladeAi : IScenarioAi<FruFulgentBladeState>, ILearnTexts
{
    public virtual string Name => "Mana – Nukemaru";
    public virtual string Group => "Mana";

    private const float FruSimUnitsToYalms = 5f / 11.855f;

    private FruFulgentBladeState state = null!;

    public void Run(FruFulgentBladeState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0f, () => MainTankTakesPandoraNorth(), deadline: 10.6f);
        ai.Move(13.2f, () => GatherInTheSafePocket(), jitter: 0f, arrivalTime: 17.2f, previewAt: 9.45f);
        ai.Move(17.2f, () => StepIntoTheFirstGap(), jitter: 0f, arrivalTime: BeforeStripsRoll(0), previewAt: 13.2f);
        for (var step = 1; step < 6; step++)
        {
            var dodge = step;
            var issuedAt = DodgeAt(dodge);
            ai.Move(issuedAt, () => StepIntoTheNextGap(dodge), jitter: 0f, arrivalTime: BeforeStripsRoll(dodge),
                previewAt: dodge == 1 ? 17.2f : DodgeAt(dodge - 1));
        }
        ai.Move(31.9f, () => StackWithYourLightParty(), arrivalTime: 34f, previewAt: DodgeAt(5));
        ai.Move(35.2f, () => MainTankTakesPandoraNorth(), deadline: 38.5f, reaction: BotReaction.Quick);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["MainTankTakesPandoraNorth"] = "Pull Pandora and hold her north: {where}",
        ["GatherInTheSafePocket"] = "Gather in the pocket the strips leave open: {where}",
        ["StepIntoTheFirstGap"] = "Step into the first gap: {where}",
        ["StepIntoTheNextGap"] = "Follow the gap as the strips roll: {where}",
        ["StackWithYourLightParty"] = "Stack with your light party for Akh Morn: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "StepIntoTheFirstGap" or "StepIntoTheNextGap" => 0.8f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static float DodgeAt(int dodge) => 19.6f + dodge * 2.05f;

    private IAiMove MainTankTakesPandoraNorth() => ByRole(role => role == PartyRole.MainTank ? MainTankNorthOfBoss : null);
    private IAiMove GatherInTheSafePocket() => ByRole(_ => state.Origin);
    private IAiMove StepIntoTheFirstGap() => ByRole(_ => Dodge(0));
    private IAiMove StepIntoTheNextGap(int dodge) => ByRole(_ => Dodge(dodge));
    private IAiMove StackWithYourLightParty() => ByRole(LightPartyStack);

    private static float BeforeStripsRoll(int dodge) => FruFulgentBladeState.HitAt(0, dodge + 1) - 0.2f;

    private static readonly Vector3 MainTankNorthOfBoss = new(0f, 0f, -6f);

    private Vector3 Dodge(int step)
    {
        var offset = step switch
        {
            0 or 5 => new Vector3(-1.15f, 0f, -2.77f),
            1 or 4 => new Vector3(1.15f, 0f, 2.77f),
            2 => new Vector3(-2.77f, 0f, 1.15f),
            _ => new Vector3(2.77f, 0f, -1.15f),
        };
        return state.Place(state.Pocket + Vector3.Transform(offset * FruSimUnitsToYalms, Quaternion.CreateFromAxisAngle(Vector3.UnitY, state.Rotation)));
    }

    private Vector3? LightPartyStack(PartyRole role)
    {
        var outward = Vector3.Normalize(state.Origin);
        var bossLeft = new Vector3(outward.Z, 0f, -outward.X);
        var side = (int)role % 2 == 0 ? -1f : 1f;
        return outward * (14.6f * FruSimUnitsToYalms) + bossLeft * (side * 9.6f * FruSimUnitsToYalms);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}

public sealed class FruFulgentBladeElementalAi : FruFulgentBladeAi
{
    public override string Name => "Elemental – Evansith";
    public override string Group => "Elemental";
}
