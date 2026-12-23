using System.Numerics;
using AnoMech.Postmortem.Stats;
using AnoMech.Windows;

namespace AnoMech.Tests.Windows;

public class FluffinessColorsTests
{
    // Solves the formula for the blame that gives this value.
    private static Rating Worth(int value, int pulls = Rating.SettledPulls) => new(104 * Math.Pow(2, (1000 - value) / 200.0) - 4, 100, pulls);

    [TestCase(899, 0)] [TestCase(900, 1)] [TestCase(999, 1)] [TestCase(1000, 2)] [TestCase(1099, 2)] [TestCase(1100, 3)]
    [TestCase(1200, 4)] [TestCase(1300, 5)] [TestCase(1399, 5)] [TestCase(1400, 6)] [TestCase(0, 0)]
    public void EveryHundredPointsHaveAColour(int value, int step)
    {
        Assert.That(Worth(value).Value, Is.EqualTo(value));
        Assert.That(FluffinessColors.Of(Worth(value)), Is.EqualTo(FluffinessColors.Scale[step].Color));
    }

    [TestCase(500)] [TestCase(1400)]
    public void AProvisionalRatingHasNone(int value) => Assert.That(FluffinessColors.Of(Worth(value, Rating.SettledPulls - 1)), Is.Null);

    [Test]
    public void EveryColourIsReadableOnADarkWindow()
    {
        var window = new Vector4(0x1A / 255f, 0x1A / 255f, 0x1A / 255f, 1);
        foreach (var (from, color) in FluffinessColors.Scale) Assert.That((Light(color) + 0.05) / (Light(window) + 0.05), Is.GreaterThan(4.5), $"{from}");
    }

    private static double Light(Vector4 c) => 0.2126 * Linear(c.X) + 0.7152 * Linear(c.Y) + 0.0722 * Linear(c.Z);
    private static double Linear(float v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
}
