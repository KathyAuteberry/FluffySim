using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Learn;

namespace AnoMech.Tests;

public class GuidanceTextTests
{
    [TestCase("StackCentre", "StackCentre")]
    [TestCase("() => DodgeSlap(slapIndex: 1, kefkaIndex: 1)", "DodgeSlap")]
    [TestCase("ResolveFirstThunder", "ResolveFirstThunder")]
    [TestCase("() => 1", "1")]
    [TestCase("", "Order")]
    [TestCase("() => AiMove.Create(SoakDiveTowers(1, 0)).NaturalOrder()", "SoakDiveTowers")]
    [TestCase("() => AiMove.All(new Vector2(0f, 0f))", "Move")]
    [TestCase("() => AiMove.Create(coords)", "Move")]
    public void TheLabelIsTheMethodTheOrderCalls(string expression, string label)
        => Assert.That(GuidanceText.Label(expression), Is.EqualTo(label));

    [TestCase(0f, -10f, "N")]
    [TestCase(10f, -10f, "NE")]
    [TestCase(10f, 0f, "E")]
    [TestCase(0f, 10f, "S")]
    [TestCase(-10f, 0f, "W")]
    [TestCase(-10f, -10f, "NW")]
    public void NorthIsMinusZ(float x, float z, string direction)
        => Assert.That(GuidanceText.Direction(new Vector3(x, 0f, z)), Is.EqualTo(direction));

    [Test]
    public void ASpotNearTheCentreIsTheMiddle()
        => Assert.That(GuidanceText.Where(new Vector3(1f, 0f, 1f)), Is.EqualTo("in the middle"));

    [Test]
    public void TheGeneratedTextNamesTheMethodAndTheSpot()
    {
        var step = new GuidanceStep("DodgeSlap", GuidanceKind.Stand, 0f, 3f) { Spot = new Vector3(9f, 0f, 0f) };
        Assert.That(GuidanceText.Describe(step, null, _ => ""), Is.EqualTo("Dodge Slap: stand E, 9y out"));
    }

    [Test]
    public void AHandWrittenTextReplacesTheGeneratedOne()
    {
        var step = new GuidanceStep("InvulnIfThePlanSaysSo", GuidanceKind.Action, 0f, 3f) { ActionId = 43 };
        var texts = new Texts(new() { ["InvulnIfThePlanSaysSo"] = "Invuln: use {action}" });
        Assert.That(GuidanceText.Describe(step, texts, id => id == 43 ? "Holmgang" : "?"), Is.EqualTo("Invuln: use Holmgang"));
    }

    private sealed class Texts(Dictionary<string, string> texts) : ILearnTexts
    {
        public IReadOnlyDictionary<string, string> LearnTexts => texts;
    }
}
