using AnoMech.Postmortem.Stats;
using AnoMech.Windows;
using Dalamud.Interface.Windowing;
using Newtonsoft.Json;

namespace AnoMech.Tests.Windows;

public class RaidRecordFeatureTests
{
    [Test]
    public void WhileLockedNothingExistsAndNoCommandIsItsOwn()
    {
        var before = Plugin.Config;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        try
        {
            var windows = new WindowSystem("locked");
            // Without a review to follow, starting the record would throw.
            using var feature = new RaidRecordFeature(null!, windows);
            foreach (var command in new[] { "stats", "stats Alex Example@Tonberry", "unlock", "unlock kupo", "unlock  stats", "", "wipe" })
                Assert.That(feature.Handles(command), Is.False, command);
            Assert.That(windows.Windows, Is.Empty);
            Assert.That(Plugin.Config.RaidRecordUnlocked, Is.False);
        }
        finally { DalamudServices.Install(nameof(Plugin.Config), before); }
    }

    [Test]
    public void ADashedCodeIsCheckedWhole()
    {
        const string code = "abcde-fghij-klmno-pqrst-uvwxy";
        Assert.That(code, Has.Length.EqualTo(29));
        var before = Plugin.Config;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        try
        {
            var typed = new List<string>();
            using var feature = new RaidRecordFeature(null!, new WindowSystem("dashed"));
            feature.Handles($"unlock {code}", t => { typed.Add(t); return false; });
            Assert.That(typed, Is.EqualTo(new[] { code }));
            Assert.That(UnlockCode.Matches(typed[0], UnlockCode.HashOf(code)), Is.True);
        }
        finally { DalamudServices.Install(nameof(Plugin.Config), before); }
    }

    [Test]
    public void ASavedConfigurationSaysNothingUntilUnlocked()
    {
        Assert.That(JsonConvert.SerializeObject(new Configuration()), Does.Not.Contain("RaidRecord"));

        var changed = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(new Configuration { RaidRecordUnlocked = true, RaidRecordEnabled = false }))!;
        Assert.That((changed.RaidRecordUnlocked, changed.RaidRecordEnabled, changed.RaidRecordInPartyFinder), Is.EqualTo((true, false, true)));
    }

    [Test]
    public void ACodeIsComparedByItsHashAndForgivesCaseAndSpaces()
    {
        var hash = UnlockCode.HashOf("made-up-for-this-test");
        Assert.That(UnlockCode.Matches(" Made-Up-For-This-Test ", hash), Is.True);
        Assert.That(UnlockCode.Matches("made-up-for-this-tes", hash), Is.False);
        Assert.That(UnlockCode.Matches("made-up-for-this-test"), Is.False);
    }
}
