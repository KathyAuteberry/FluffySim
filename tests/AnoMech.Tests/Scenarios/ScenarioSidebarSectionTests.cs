using System.Linq;
using AnoMech.Scenarios;

namespace AnoMech.Tests.Scenarios;

public class ScenarioSidebarSectionTests
{
    [Test]
    public void EveryZoneIsListedOnceUnderItsSection()
    {
        var catalog = ScenarioCatalog.Create();
        var listed = catalog.SidebarSections
            .SelectMany(section => section.Duties.SelectMany(duty => duty.Zones.Select(zone => (section.Title, zone))))
            .ToList();
        Assert.That(listed.Select(entry => entry.zone), Is.EquivalentTo(catalog.Zones));
        Assert.That(listed.All(entry => entry.Title == (entry.zone.IsFluffySimNative ? "FluffySim Native" : "Upstream")));
    }

    [Test]
    public void EachDutyHasOneHeaderPerSection()
    {
        foreach (var section in ScenarioCatalog.Create().SidebarSections)
            Assert.That(section.Duties.Select(duty => duty.Title), Is.Unique, section.Title);
    }

    [Test]
    public void ZonesSharingADisplayNameShareAHeader()
    {
        foreach (var duty in ScenarioCatalog.Create().SidebarSections.SelectMany(section => section.Duties))
            Assert.That(duty.Zones.Select(zone => zone.DisplayName), Is.All.EqualTo(duty.Title));
    }
}
