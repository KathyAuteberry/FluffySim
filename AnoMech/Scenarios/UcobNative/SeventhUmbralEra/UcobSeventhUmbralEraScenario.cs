using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.SeventhUmbralEra;

// Nael leaves, Bahamut Prime lands and the party lives through the blast on its tank limit break.
public sealed class UcobSeventhUmbralEraScenario : IScenario
{
    public const float HitAt = 8f;
    public static readonly float[] FlamesAt = [HitAt + 2.97f, HitAt + 3.99f, HitAt + 5.08f];
    public const float BlazeAt = HitAt + 7.94f;
    public const float BahamutTargetableAt = HitAt + 11.04f;
    private const float DalamudFiresFor = 9.9f;

    public string Name => "Seventh Umbral Era";
    public IPhase Phase => UcobNativeZone.Nael;
    public float BgmSecondsAtStart => 128.3f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobSeventhUmbralEraAi()];

    private UcobHazards? hazards;

    public void Run(SimWorld world, int? selectedAi)
    {
        hazards = new UcobHazards(world, 6);
        hazards.AddAllNeurolinks();
        var nael = UcobNativeSpawn.Nael(world, new Placement(Vector3.Zero, 0f));
        var bahamut = UcobNativeSpawn.BahamutPrime(world, new Placement(Vector3.Zero, 0f), visible: false);

        if (selectedAi is { } idx && idx < AiStrats.Count) ((UcobSeventhUmbralEraAi)AiStrats[idx]).Run(world);

        world.Events.Add(HitAt - 5.31f, () => nael?.SetTargetable(false));
        world.Events.Add(HitAt - 5.22f, () => nael?.PlayActionTimeline(TimelineId.Vanish));
        world.Events.Add(HitAt - 4.14f, () => world.Map.SetWeather(30, transition: 1f));
        world.Events.Add(HitAt - 0.96f, () => bahamut?.PlayActionTimeline(TimelineId.BahamutLands));
        world.Events.Add(HitAt - 0.90f, () => UcobNativeSpawn.GroundObject(world, EObjId.SeventhUmbralEra, Vector3.Zero, lifetime: DalamudFiresFor));
        world.Events.Add(HitAt, () => hazards.HelperAt(Vector3.Zero)?.Cast(Actions.SeventhUmbralEra));
        foreach (var at in FlamesAt) world.Events.Add(at, () => hazards.HelperAt(Vector3.Zero)?.Cast(Actions.CalamitousFlame));
        world.Events.Add(BlazeAt, () => hazards.HelperAt(Vector3.Zero)?.Cast(Actions.CalamitousBlaze));
        world.Events.Add(BahamutTargetableAt, () => bahamut?.SetTargetable(true));
        world.Events.Add(HitAt + 13f, () => { });
    }

    public void RunInstanceEvents(SimWorld world)
    {
        world.Party.LimitBreak.Set(3f);
        world.Events.Add(HitAt - 4.14f, () => world.SwitchBgm(UcobNativeZone.Bahamut.Bgm));
    }

    public void Tick(float delta, float elapsed) => hazards?.Tick();
}
