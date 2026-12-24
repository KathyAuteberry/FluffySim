using System;
using AnoMech.Core.Game;

namespace AnoMech.Windows;

// Which buttons the run's one row holds. A local stay always has Stop, Start/Restart and Leave, so
// they keep their places from the first run to the last.
public readonly record struct ScenarioRunControls(bool Stop, bool StopEnabled, bool Start, bool Leave, bool LeaveEnabled, bool Pause)
{
    public int Count => (Stop ? 1 : 0) + (Start ? 1 : 0) + (Leave ? 1 : 0) + (Pause ? 1 : 0);

    // sessionRunActive: a multiplayer run counts from its start handshake, before Game has one.
    public static ScenarioRunControls Evaluate(Game game, bool inSession, bool sessionRunActive)
    {
        var inInstance = game.World.Map.IsInInstance;
        var unfinished = game.IsPreparingScenario || (inSession ? sessionRunActive : game.IsScenarioActive);
        return new(
            Stop: unfinished || !inSession && inInstance,
            StopEnabled: unfinished,
            Start: !inSession || !unfinished,
            Leave: inInstance,
            LeaveEnabled: inSession || !game.IsPreparingScenario,
            Pause: unfinished && ScenarioPauseControls.Evaluate(game, inSession).Visible);
    }

    public static float ButtonWidth(float available, float spacing, int count, float preferred)
        => count < 1 ? preferred : MathF.Min(preferred, MathF.Floor((available - spacing * (count - 1)) / count));
}
