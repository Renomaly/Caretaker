using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Everything in his bubble can be read: 4.5 is the least for text by the WCAG formula.</summary>
public class CaretakerColoursTests
{
    public static TheoryData<CaretakerColour> Names => [.. Enum.GetValues<CaretakerColour>()];

    [Theory]
    [MemberData(nameof(Names))]
    public void WordsCanBeRead(CaretakerColour name)
    {
        var colours = CaretakerColours.In(name);
        Assert.Equal(name, colours.Colour);
        foreach (var ink in new[] { colours.Text, colours.Names, colours.Muted, colours.Faint }.Concat(Enum.GetValues<Tone>().Select(colours.Of)))
        {
            Assert.InRange(Contrast(ink, colours.Surface), 4.5, 21);
        }

        Assert.InRange(Contrast(colours.Text, colours.Surface3), 4.5, 21);
        Assert.InRange(Contrast(colours.Muted, colours.Surface2), 4.5, 21);
        Assert.InRange(Contrast(colours.OnAccent, colours.Accent), 4.5, 21);
        Assert.InRange(Contrast(colours.OnAccent, colours.AccentHover), 4.5, 21);
    }

    [Fact]
    public void AColourThatIsNotThereGivesTheFirst() => Assert.Equal(CaretakerColour.Ocean, CaretakerColours.In((CaretakerColour)99).Colour);

    private static double Contrast(Vector4 a, Vector4 b)
    {
        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
    }

    private static double Luminance(Vector4 c) => (0.2126 * Linear(c.X)) + (0.7152 * Linear(c.Y)) + (0.0722 * Linear(c.Z));

    private static double Linear(double c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
}
