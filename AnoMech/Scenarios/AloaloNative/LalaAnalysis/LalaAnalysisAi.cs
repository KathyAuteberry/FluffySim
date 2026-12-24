using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.LalaAnalysis;

public sealed class LalaAnalysisAi : IScenarioAi<LalaAnalysisState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float IntoTheSafeQuarter = 4.5f;
    private const float TargetedLightLands = 32.05f;
    private static readonly float[] TurnsBeforeTheLight = [0.4f, 0.2f, 0.05f];
    private static readonly IReadOnlyDictionary<PartyRole, float> AlongTheMiddleRow =
        new Dictionary<PartyRole, float> { [MainTank] = -3f, [PhysRangedDps] = 3f, [RegenHealer] = -9f, [MeleeDpsA] = 9f };

    private LalaAnalysisState state = null!;
    private SimWorld world = null!;

    public void Run(LalaAnalysisState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, InTheMiddleRow, jitter: 0f);
        ai.Move(17.6f, IntoTheSafeQuarterOfTheBlight, jitter: 0f);
        ai.Move(23.45f, InTheMiddleRow, jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        foreach (var before in TurnsBeforeTheLight)
        {
            world.Events.Add(LalaAnalysisScenario.RadianceAt(state.Globes[0].Step) - before, () => FaceWithTheFirstUnseen(state.GlobeAt(0)));
            world.Events.Add(LalaAnalysisScenario.RadianceAt(state.Globes[1].Step) - before, () => FaceWithTheFirstUnseen(state.GlobeAt(1)));
            world.Events.Add(TargetedLightLands - before, FaceLalaWithTheTurnedUnseen);
        }
    }

    private static IAiMove InTheMiddleRow() => AiMove.ByRole([.. AlongTheMiddleRow.Select(kv => (kv.Key, new Vector2(kv.Value, 0f)))]);

    private IAiMove IntoTheSafeQuarterOfTheBlight()
    {
        var safe = new Vector2(MathF.Sin(state.Blight.SafeFacing), MathF.Cos(state.Blight.SafeFacing)) * IntoTheSafeQuarter;
        var across = new Vector2(safe.Y, -safe.X) / IntoTheSafeQuarter;
        return AiMove.ByRole((MainTank, safe - across * 0.5f), (PhysRangedDps, safe + across * 0.5f), (RegenHealer, safe - across * 1.5f), (MeleeDpsA, safe + across * 1.5f));
    }

    private void FaceWithTheFirstUnseen(Vector2 source) => Face(role => state.FirstUnseen[role], source);

    private void FaceLalaWithTheTurnedUnseen() => Face(state.SecondUnseen, Vector2.Zero);

    private void Face(Func<PartyRole, Unseen> side, Vector2 source)
    {
        foreach (var role in LalaAnalysisState.Seats)
        {
            if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var at = new Vector2(member.Position.X, member.Position.Z);
            member.SetRotation(LalaAnalysisState.FacingFor(at, side(role), source));
        }
    }
}
