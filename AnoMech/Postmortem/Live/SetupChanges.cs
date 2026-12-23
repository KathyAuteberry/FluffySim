using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem.Live;

// Applies what was detected and words it for Echo: one line for each party joined and each role called,
// also when it only confirms what was set.
public static class SetupChanges
{
    public static string Joined(ReviewSettings settings, Listing listing)
    {
        var roleBack = settings.EndParty() ? RoleBack(settings) : null;
        var duty = ReviewDuties.Of(listing.Territory)!;
        var said = StrategyTerms.Read(listing.Territory, listing.Description);
        var before = settings.Trine;
        settings.DetectTrine(said.Trine);
        var changed = said.Group != null && settings.SetStrategy(listing.Territory, said.Group) || said.Trine != null && settings.Trine != before;
        var trineBack = before != null && settings.Trine == null ? TrineBack : null;
        return Line(Strategy(settings, duty, said, changed), trineBack, roleBack);
    }

    public static string Called(ReviewSettings settings, PartyRole role, uint job)
    {
        var name = RoleCall.Label(role);
        return Line(
            settings.CallRole(role)
                ? $"Wipe review now assumes you are {name} in this party, going by your chat message."
                : $"Wipe review stays with you as {name} in this party: your chat message says so too.",
            job == 0 || RoleCall.Fits(role, job) ? null : $"Your current job can't be {name}, so it counts once you change job.");
    }

    // Null when nothing had been detected for that party.
    public static string? Left(ReviewSettings settings)
    {
        var roleBack = settings.EndParty() ? RoleBack(settings) : null;
        var before = settings.Trine;
        settings.DetectTrine(null);
        var trineBack = settings.Trine != before ? TrineBack : null;
        return roleBack == null && trineBack == null ? null : Line(trineBack, roleBack);
    }

    private static string Strategy(ReviewSettings settings, ReviewDuty duty, Described said, bool changed)
    {
        var strategy = ReviewDuties.Strategy(duty.Territory, settings.Saved(duty.Territory))?.Label;
        var trine = duty.Territory == ReviewDuties.DancingMad ? settings.Trine : null;
        var used = List(strategy, Name(trine));
        if (changed) return $"Wipe review now assumes {List(strategy, Name(said.Trine))} in {duty.Name}, going by the party's description.";
        if (said.Trine != null && trine == null)
            return $"The party's description names the {Name(said.Trine)}, which doesn't go with {strategy}, so wipe review stays on {strategy} in {duty.Name}.";
        if (said.Group != null || said.Trine != null)
        {
            var kept = said.Trine == null && trine != null ? $" It also keeps the {Name(trine)} you chose." : "";
            return $"Wipe review stays on {List(said.Group == null ? null : strategy, Name(said.Trine))} in {duty.Name}: the party's description says so too.{kept}";
        }
        var stays = used == "" ? $"tells the strategy from each pull in {duty.Name}" : $"stays on {used} in {duty.Name}";
        return said.Unclear ? $"The party's description is unclear about the strategy, so wipe review {stays}." : $"The party's description names no strategy wipe review recognises, so it {stays}.";
    }

    private const string TrineBack = "Wipe review no longer assumes the old Trine in Dancing Mad (Ultimate); that was your last party's.";

    private static string RoleBack(ReviewSettings settings)
        => settings.Role is { } role ? $"New or no party: wipe review assumes you are {RoleCall.Label(role)} again, as set in the settings."
            : "New or no party: wipe review tells your role from the log again.";

    private static string? Name(TrineVersion? trine) => trine switch { TrineVersion.New => "new Trine", TrineVersion.Old => "old Trine", _ => null };

    private static string List(params string?[] parts) => string.Join(", ", parts.Where(p => p != null));

    private static string Line(params string?[] sentences) => string.Join(" ", sentences.Where(s => s != null));
}
