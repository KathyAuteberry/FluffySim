using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UwuNative.Annihilation;
using AnoMech.Scenarios.UwuNative.Predation;
using AnoMech.Scenarios.UwuNative.Suppression;

namespace AnoMech.Scenarios.UwuNative.Ultima;

// The Ultima Weapon from Ultimate Predation to the end of Ultimate Suppression, each mechanic's own
// scenario started where seven retail pulls have it. Primal Roulette and later are not covered by
// any recording yet. Each mechanic brings its own bosses, so they step out and back in between.
public sealed class UwuUltimaScenario : IScenario
{
    public static readonly float AnnihilationStartsAt = 78.34f;
    public static readonly float SuppressionStartsAt = 136.30f;
    // A mechanic's last hits can land after the next one starts.
    private const float StageLinger = 3f;

    public string Name => "Full Phase";
    // No recording reaches past Aetheric Boom, so the run stops after Ultimate Suppression.
    public bool IsIncomplete => true;
    public IPhase Phase => UwuNativeZone.Ultima;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuUltimaAi()];

    private SimWorld world = null!;
    private IScenario? stage;
    private float stageStarted;
    private HashSet<ISimObject> retained = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        stage = null;
        retained.Clear();
        world.Events.Add(0f, () => Begin(new UwuPredationScenario(), selectedAi));
        world.Events.Add(AnnihilationStartsAt, () => Begin(new UwuAnnihilationScenario(), selectedAi));
        world.Events.Add(SuppressionStartsAt, () => Begin(new UwuSuppressionScenario(), selectedAi));
    }

    public void Tick(float delta, float elapsed) => stage?.Tick(delta, elapsed - stageStarted);

    private void Begin(IScenario next, int? selectedAi)
    {
        if (stage is not null)
        {
            var leftovers = world.Children.Where(child => !retained.Contains(child)).ToArray();
            world.Events.Add(StageLinger, () =>
            {
                foreach (var child in leftovers) child.Despawn();
            });
        }
        retained = world.Children.ToHashSet();
        stage = next;
        stageStarted = world.Events.Elapsed;
        next.Run(world, selectedAi);
        next.RunInstanceEvents(world);
    }
}

// Each mechanic runs its own scenario's strat.
public sealed class UwuUltimaAi : IScenarioAi
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";
}
