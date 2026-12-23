using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace AnoMech.Core.Native.Implementations;

// Who is in the Party Finder listing the player has open. The client keeps this after the player
// opens one; it is only read here. Never ask the game for a listing, a refresh or a plate.
internal static unsafe class OpenedListing
{
    public static List<ulong> Members()
    {
        var members = new List<ulong>();
        var agent = AgentLookingForGroup.Instance();
        if (agent == null) return members;
        ref var listing = ref agent->LastViewedListing;
        var ids = listing.MemberContentIds;
        for (var i = 0; i < ids.Length && i < listing.TotalSlots; i++)
            if (ids[i] != 0) members.Add(ids[i]);
        return members;
    }
}
