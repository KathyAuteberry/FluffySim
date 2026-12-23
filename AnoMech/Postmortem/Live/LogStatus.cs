namespace AnoMech.Postmortem.Live;

public enum LogState { Starting, Off, NoFolder, WritingOff, NoLog, Idle, Following, Silent, Failed }

public sealed record LogStatus(LogState State, string? Folder = null)
{
    public bool IsProblem => State is LogState.NoFolder or LogState.WritingOff or LogState.NoLog or LogState.Silent or LogState.Failed;

    public string Text => State switch
    {
        LogState.Starting => "Looking for the network log...",
        LogState.Off => "Wipe review is turned off.",
        LogState.NoFolder => "No log folder found. Install IINACT, or set the folder your ACT network logs are in.",
        LogState.WritingOff => "No log is being written: turn on \"Write out network log file\" in IINACT.",
        LogState.NoLog => "No log is being written: the log folder has no Network_*.log file.",
        LogState.Idle => "Waiting for a supported duty.",
        LogState.Following => "Reading the log. The cause appears in Echo chat a few seconds after a wipe.",
        LogState.Silent => "No log is being written: nothing new has arrived for a while. Check that IINACT or ACT is running.",
        _ => "The log could not be read. The Dalamud log has the error.",
    };
}
