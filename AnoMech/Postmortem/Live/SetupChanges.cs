using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem.Live;

// Applies what was detected and words it for Echo. Nothing changed means nothing to say.
public static class SetupChanges
{
    public static IEnumerable<string> Joined(ReviewSettings settings, Listing listing)
    {
        if (settings.EndParty()) yield return RoleBack(settings);
        var said = StrategyTerms.Read(listing.Territory, listing.Description);
        var before = settings.Trine;
        settings.DetectTrine(said.Trine);
        var changed = said.Group != null && settings.SetStrategy(listing.Territory, said.Group);
        var trine = settings.Trine != before && settings.Trine != null || changed && said.Trine != null ? "old Trine" : null;
        if (changed || trine != null)
        {
            var plays = string.Join(", ", new[] { ReviewDuties.Strategy(listing.Territory, settings.Strategy(listing.Territory))?.Label, trine }.Where(p => p != null));
            yield return $"Wipe review now assumes {plays} in {ReviewDuties.Of(listing.Territory)!.Name}, going by the party's description.";
        }
        if (before != null && settings.Trine == null) yield return TrineBack;
    }

    public static string? Called(ReviewSettings settings, PartyRole role, uint job)
    {
        if (!settings.CallRole(role)) return null;
        var name = RoleCall.Label(role);
        return $"Wipe review now assumes you are {name} in this party, going by your chat message."
            + (job == 0 || RoleCall.Fits(role, job) ? "" : $" Your current job can't be {name}, so it counts once you change job.");
    }

    public static IEnumerable<string> Left(ReviewSettings settings)
    {
        if (settings.EndParty()) yield return RoleBack(settings);
        var before = settings.Trine;
        settings.DetectTrine(null);
        if (settings.Trine != before) yield return TrineBack;
    }

    private const string TrineBack = "Wipe review no longer assumes the old Trine in Dancing Mad (Ultimate); that was your last party's.";

    private static string RoleBack(ReviewSettings settings)
        => settings.Role is { } role ? $"New or no party: wipe review assumes you are {RoleCall.Label(role)} again, as set in the settings."
            : "New or no party: wipe review tells your role from the log again.";
}
