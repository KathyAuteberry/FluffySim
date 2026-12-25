using AnoMech.Windows;

namespace AnoMech.Tests.Windows;

public class FluffinessNoteTests
{
    // The window opens 1000 wide, and a character of the default font is about 8 on average.
    [Test]
    public void TheNoteFitsOneLineOfTheDefaultWindow() => Assert.That(FluffinessNote.Line, Has.Length.LessThanOrEqualTo(110));
}
