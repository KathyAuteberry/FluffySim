using System;
using AnoMech.Core.Game;

namespace AnoMech.Windows;

// The run's one row of buttons, always in the order Start/Restart, Stop, Leave, Pause. Start is
// always there, and a stay always has Stop and Leave, so no button moves under the cursor when a
// run starts or ends.
public readonly record struct ScenarioRunControls(bool StartEnabled, bool Stop, bool StopEnabled, bool Leave, bool LeaveEnabled, bool Pause)
{
    private const int Places = 4;

    // sessionRunActive: a multiplayer run counts from its start handshake, before Game has one.
    public static ScenarioRunControls Evaluate(Game game, bool inSession, bool sessionRunActive)
    {
        var inInstance = game.World.Map.IsInInstance;
        var unfinished = game.IsPreparingScenario || (inSession ? sessionRunActive : game.IsScenarioActive);
        return new(
            StartEnabled: !inSession || !unfinished,
            Stop: unfinished || inInstance,
            StopEnabled: unfinished,
            Leave: inInstance,
            LeaveEnabled: inSession || !game.IsPreparingScenario,
            Pause: unfinished && ScenarioPauseControls.Evaluate(game, inSession).Visible);
    }

    // Room for every place, however many are shown, so the widths never change either. Leave gets
    // what its label needs and the others share the rest.
    public static (float Button, float Leave) Widths(float available, float spacing, float preferred, float leaveLabel)
    {
        var room = available - spacing * (Places - 1);
        var leave = MathF.Max(MathF.Min(preferred, MathF.Floor(room / Places)), MathF.Ceiling(leaveLabel));
        return (MathF.Min(preferred, MathF.Floor((room - leave) / (Places - 1))), leave);
    }
}
