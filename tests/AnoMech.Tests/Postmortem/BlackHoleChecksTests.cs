using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Log;
using NUnit.Framework;

namespace AnoMech.Tests.Postmortem;

public class BlackHoleChecksTests
{
    private const string Sign = "29|", BlackHoleCast = "|BAFB|";

    [Test]
    public void TakingTheWrongTetherIsTheCause()
    {
        var verdict = Verdict("wrong-tether");
        var cause = verdict.Cause!;

        Assert.That(cause.AtFault.Select(m => m.Name), Is.EqualTo(new[] { "Player 4" }));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(cause.Summary, Does.Contain("(Bind 1) took Attack 3's tether instead of Attack 1's"));
        Assert.That(cause.Victims.Select(verdict.Pull.NameOf), Is.EqualTo(new[] { "Player 6" }));
    }

    [Test]
    public void ACrustLostToThunderIsOnlyMentionedBesideTheCause()
    {
        var other = Verdict("wrong-tether").Others.Single();

        Assert.That(other.Mechanic, Is.EqualTo("Thunder III"));
        Assert.That(other.AtFault.Single().Name, Is.EqualTo("Player 2"));
        Assert.That(other.Impact, Is.EqualTo(Impact.Hurts));
    }

    [Test]
    public void WithoutSignsTheOrderIsGuessedAndTheVerdictSaysSo()
    {
        var cause = Verdict("wrong-tether", line => !line.StartsWith(Sign)).Cause!;

        Assert.That(cause.AtFault.Single().Name, Is.EqualTo("Player 4"));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Likely));
    }

    [Test]
    public void AccretionRunningOutNamesNobody()
    {
        var cause = Verdict("accretion").Cause!;

        Assert.That(cause.Mechanic, Is.EqualTo("Accretion"));
        Assert.That(cause.Summary, Does.StartWith("Player 1's Accretion ran out"));
        Assert.That(cause.AtFault, Is.Empty);
    }

    [Test]
    public void AnEarlyLostCrustIsTracedBackToTheBlackHoleThatWasTouched()
    {
        var cause = Verdict("touched-orb").Cause!;

        Assert.That(cause.Summary, Is.EqualTo("Player 4 ran into a black hole"));
        Assert.That(cause.AtFault.Single().Name, Is.EqualTo("Player 4"));
    }

    [Test]
    public void ADpsWhoTakesTheTankbusterTwiceIsNamedEvenThoughTheCrustSavedThemOnce()
    {
        var cause = Verdict("buster-twice").Cause!;

        Assert.That(cause.AtFault.Single().Name, Is.EqualTo("Player 2"));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(cause.Detail, Does.StartWith("The first hit used up the Primordial Crust"));
    }

    [Test]
    public void StandingInSlapHappyIsCertainWhoeverElseWasLow()
    {
        var cause = Verdict("slap-crust").Cause!;

        Assert.That(cause.AtFault.Single().Name, Is.EqualTo("Player 4"));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(cause.Summary, Does.Contain("Slap Happy, which nobody should ever stand in"));
    }

    [Test]
    public void ACleanPassFindsNothing() => Assert.That(Findings(Verdict("clean")), Is.Empty);

    // The same pull up to just before the wrong tether: one player ran into a black hole and another lost
    // their crust to Thunder III, but nobody has died of either.
    [Test]
    public void MistakesThatCostNothingAreNotReported()
    {
        var verdict = Verdict("wrong-tether", secondsAfterCast: 44);

        Assert.That(verdict.Pull.Hits.Any(h => h.Action == 0xBCCD && verdict.Pull.Get(h.Target) != null), Is.True);
        Assert.That(Findings(verdict), Is.Empty);
    }

    private static IEnumerable<Finding> Findings(Verdict v) => v.Others.Concat(v.Chain).Concat(new[] { v.Cause, v.Suspect }.OfType<Finding>()).Distinct();

    private static Verdict Verdict(string fixture, Func<string, bool>? keep = null, double secondsAfterCast = double.MaxValue)
    {
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", $"black-hole-{fixture}.log.gz");
        using var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress));
        var pullReader = new PullReader(id => id == 1363);
        DateTimeOffset? cast = null;
        while (reader.ReadLine() is { } raw)
        {
            if (keep?.Invoke(raw) == false || !LogLine.TryParse(raw, out var line)) continue;
            if (cast == null && raw.StartsWith("20|") && raw.Contains(BlackHoleCast)) cast = line.Time;
            if (cast is { } start && (line.Time - start).TotalSeconds > secondsAfterCast) break;
            if (pullReader.Feed(line) is { } done) return Analyzer.Run(done, new("Mana"));
        }
        return Analyzer.Run(pullReader.Finish()!, new("Mana"));
    }
}
