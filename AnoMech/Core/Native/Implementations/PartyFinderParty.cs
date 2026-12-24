using System;
using System.Collections.Generic;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace AnoMech.Core.Native.Implementations;

// What the client already holds about the Party Finder listing on screen and the party the player is
// in. Only read, like OpenedListing. UNVERIFIED in game: Category and DutyId of an ultimate's listing.
internal static unsafe class PartyFinderParty
{
    public readonly record struct Shown(ulong Id, ulong Leader, uint Duty, string Description);

    // Null while no listing is open or it isn't for a high-end duty.
    public static Shown? Listing()
    {
        var addon = Plugin.GameGui.GetAddonByName("LookingForGroupDetail");
        if (addon.IsNull || !addon.IsReady || !addon.IsVisible) return null;
        var agent = AgentLookingForGroup.Instance();
        if (agent == null) return null;
        ref var listing = ref agent->LastViewedListing;
        // In the other categories DutyId numbers something else, a zone for example.
        if (listing.ListingId == 0 || listing.LeaderContentId == 0 || listing.Category != AgentLookingForGroup.DutyCategory.HighEndDuty) return null;
        var comment = listing.Comment;
        var end = comment.IndexOf((byte)0);
        return new(listing.ListingId, listing.LeaderContentId, listing.DutyId, SeString.Parse(end < 0 ? comment : comment[..end]).TextValue);
    }

    // Content IDs. Outside a duty the members of a cross-world party are only in the second list.
    public static List<ulong> Members()
    {
        var members = new List<ulong>();
        foreach (var member in Plugin.PartyList)
            if (member.ContentId != 0) members.Add((ulong)member.ContentId);
        var cross = InfoProxyCrossRealm.Instance();
        if (cross == null || !cross->IsInCrossRealmParty || cross->LocalPlayerGroupIndex >= cross->CrossRealmGroups.Length) return members;
        ref var group = ref cross->CrossRealmGroups[cross->LocalPlayerGroupIndex];
        for (var i = 0; i < group.GroupMemberCount && i < group.GroupMembers.Length; i++)
            if (group.GroupMembers[i].ContentId is not 0 and var id && !members.Contains(id)) members.Add(id);
        return members;
    }
}
