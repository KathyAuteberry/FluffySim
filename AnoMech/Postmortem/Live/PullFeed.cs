using System;
using AnoMech.Postmortem.Log;
using AnoMech.Postmortem.Stats;

namespace AnoMech.Postmortem.Live;

// Log lines in, a finished report out whenever a pull ends. `setup` is asked once per pull, on the
// thread that reads the log.
public sealed class PullFeed(Func<Pull, PartySetup>? setup = null, Func<string, bool>? isMe = null, Action<string>? warn = null, Action<Pull>? simulated = null)
{
    private readonly PullReader reader = new(Analyzer.Follows);
    private uint owner;

    // Takes in who and where without reporting pulls that are over; their contents were skipped.
    public void Prime(in LogLine line) => Take(line);

    public PullReport? Feed(in LogLine line) => Report(Take(line));

    public PullReport? Finish() => Report(reader.Finish());

    private Pull? Take(in LogLine line)
    {
        // The character the log was recorded on.
        if (line.Type == 2) owner = line.Hex(2);
        return reader.Feed(line);
    }

    private PullReport? Report(Pull? pull)
    {
        if (pull is not { InInstance: true })
        {
            if (pull != null) simulated?.Invoke(pull);
            return null;
        }
        var me = pull.Get(owner) is { } member && (isMe == null || isMe(member.Name)) ? owner : 0;
        try
        {
            var played = setup?.Invoke(pull);
            var verdict = Analyzer.Run(pull, played, me, (check, e) => warn?.Invoke($"{check.GetType().Name} failed: {e}"));
            var report = PullReport.From(verdict, me);
            report.Facts = PullFacts.Of(verdict, me) with { Setup = played };
            return report;
        }
        catch (Exception e)
        {
            warn?.Invoke($"Pull {pull.Index} could not be analysed: {e}");
            return PullReport.Failed(pull, me);
        }
    }
}
