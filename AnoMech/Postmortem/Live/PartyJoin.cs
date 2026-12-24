using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Postmortem.Live;

// A Party Finder listing as the client shows it. Leader and party members are content IDs.
public sealed record Listing(ulong Id, ulong Leader, uint Territory, string Description);

// Left means that whatever party came before is over, seen joining or not.
public enum PartyChange { None, Joined, Left }

// Tells when the player joins the party of the listing they had open: a new party forms around them
// shortly after the listing was on screen, and its recruiter is in it. Kept in memory only.
public sealed class PartyJoin
{
    private static readonly TimeSpan ListingFresh = TimeSpan.FromSeconds(60);
    // The member list may fill in over a few moments.
    private static readonly TimeSpan Forming = TimeSpan.FromSeconds(5);
    // The list can be empty for a moment without the party being gone.
    private static readonly TimeSpan Gone = TimeSpan.FromSeconds(10);

    private Listing? open;
    private DateTimeOffset openAt, formedAt;
    private DateTimeOffset? aloneSince;
    private Listing? candidate;
    private HashSet<ulong>? members;

    public Listing? Joined { get; private set; }

    public PartyChange Observe(DateTimeOffset now, ulong me, IEnumerable<ulong> party, Listing? shown)
    {
        if (shown != null) (open, openAt) = (shown, now);
        else if (now - openAt > ListingFresh) open = null;

        var others = party.Where(id => id != 0 && id != me).ToHashSet();
        // The party the player was already in when watching began was joined unseen.
        if (members == null)
        {
            members = others;
            return PartyChange.None;
        }
        if (others.Count == 0)
        {
            aloneSince ??= now;
            if (now - aloneSince < Gone) return PartyChange.None;
            var ended = members.Count > 0;
            (members, candidate, Joined) = (others, null, null);
            return ended ? PartyChange.Left : PartyChange.None;
        }
        aloneSince = null;
        var formed = !members.Overlaps(others);
        members = others;
        if (formed)
        {
            (formedAt, candidate) = (now, open);
            if (TryJoin(now)) return PartyChange.Joined;
            Joined = null;
            return PartyChange.Left;
        }
        return TryJoin(now) ? PartyChange.Joined : PartyChange.None;
    }

    private bool TryJoin(DateTimeOffset now)
    {
        if (candidate == null || now - formedAt > Forming || !members!.Contains(candidate.Leader)) return false;
        (Joined, candidate) = (candidate, null);
        return true;
    }
}
