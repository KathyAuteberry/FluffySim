using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace AnoMech.Core.Native.Implementations;

// What is in the Party Finder listing the player has open. The client keeps this after the player
// opens one; it is only read here. Never ask the game for a listing, a refresh or a plate.
internal static unsafe class OpenedListing
{
    // Null for a listing that isn't for one particular duty.
    public static uint? Territory()
    {
        var agent = AgentLookingForGroup.Instance();
        return agent == null ? null : Territory(agent->LastViewedListing.Category, agent->LastViewedListing.DutyId);
    }

    // The ID is a duty's row only in these categories; a roulette or a hunt counts in a list of its own.
    internal static uint? Territory(AgentLookingForGroup.DutyCategory category, uint duty)
        => category is AgentLookingForGroup.DutyCategory.Dungeons or AgentLookingForGroup.DutyCategory.Trials or AgentLookingForGroup.DutyCategory.Raids or AgentLookingForGroup.DutyCategory.HighEndDuty
           && Natives.Data.ContentFinderCondition(duty) is { Territory: not 0 } row ? row.Territory : null;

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
