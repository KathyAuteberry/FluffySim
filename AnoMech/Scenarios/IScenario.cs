using AnoMech.Core.Game.Party;
using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios;

// The mechanic timeline for one encounter fragment. Shared identity lives on the owning
// IZone (via Phase.Zone) and IPhase; a scenario declares only what is its own.
public interface IScenario : IWorldEventListener
{
    string Name { get; }

    string MenuName => Name;
    // Full UI label only; FullName remains the saved-selection identity.
    string? DisplayNameOverride => null;
    bool IsIncomplete => false;
    bool EnablePhaseBgm => !IsIncomplete;

    // Its phase — usually `=> TopZone.P5`.
    IPhase Phase { get; }

    // The seats bots and players fill; a seat outside it is never spawned.
    PartyLayout Party => Phase.Zone.Party;

    bool SupportsSolo => false;

    bool SupportsMultiplayer => false;

    // Selectable strats. Run's selectedAi indexes this (null = solo); region buttons derive
    // from each strat's IScenarioAi.Group.
    IReadOnlyList<IScenarioAi> AiStrats { get; }

    // How far into the phase's track the real fight is when this scenario starts.
    float BgmSecondsAtStart => 0f;

    // The track at this scenario's start where the fight has moved past the phase's own.
    ushort? Bgm => null;

    // Seconds between the start and Run, for walking into the opening positions. The world
    // ticks but the event clock holds at 0, so the fight's times stay as written.
    float LeadInSeconds => 0f;
    const float OpeningLeadInSeconds = 3f;

    // Where a seat stands when the run is started, before the lead-in; null leaves a bot on the
    // spawn ring and the player where they are. Asked on every client, so it must not read the run's rolls.
    Placement? StartPlacement(PartyRole role) => null;

    // What already stands in the arena during the lead-in, e.g. bosses whose spot the tanks
    // must read. Host only, before Run.
    void RunLeadIn(SimWorld world) { }

    void Run(SimWorld world, int? selectedAi);
    void Tick(float delta, float elapsed) { }

    // The fight-wide rolls only: one setting the whole sim shares.
    void DrawSettings() { }

    // Mechanic roles a single player carries -- a Limit Cut number, an Accretion, a tether. Not
    // part of DrawSettings: these are per seat, and mixing them into the fight-wide panel is
    // what made them hard to read. Drawn in their own dialog instead.
    bool HasPerPlayerSettings => false;
    void DrawPerPlayerSettings() { }

    // Stays editable while a multiplayer fight is running, unlike DrawSettings (e.g. a bot
    // tank's mitigation plan).
    void DrawMultiplayerSettings() { }

    // The overrides object DrawSettings edits, for the lobby's read-only summary
    // (ScenarioSettingsSummary); null when there is nothing to configure.
    object? SettingsOverrides => null;

    // Per-player settings the fight can't produce together (see SettingsConflicts). A start is
    // refused while this is non-empty, rather than running something the host didn't ask for.
    IReadOnlyList<string> SettingsConflicts => [];

    // Deterministic instance-progress replay (native DirectorUpdate/AddEffect calls) with no
    // host-only dependency, so ScenarioSession.Start schedules it for a peer too.
    void RunInstanceEvents(SimWorld world) { }

    // Learn Mode: offered only where the scenario's strats give the player's seat deadlines.
    bool SupportsLearnMode => false;

    // The mechanics on the Learn Mode timeline bar, in resolve order.
    IReadOnlyList<LearnMarker> LearnTimeline => [];

    // The current run's debuffs and what they mean for the player's seat, shown below the timeline.
    LearnSheet? LearnSheet => null;

    // Lines to decode for the current run (a boss's quote and what it means); Learn Mode pauses on each.
    IReadOnlyList<LearnNote> LearnNotes => [];

    // When Learn Mode pauses and slows down; null for the generic rules (LearnAssist).
    LearnPacing? LearnPacing => null;

    // Extra Learn Mode panel content below the sheet, drawn with ImGui.
    void DrawLearnPanel(PlayerGuidance guidance) { }
}

public static class ScenarioExtensions
{
    // Menu label, e.g. "P5 Delta".
    public static string DisplayName(this IScenario scenario) => Core.Game.Game.DisplayName(scenario);

    public static string FullName(this IScenario scenario) => Core.Game.Game.FullName(scenario);
}
