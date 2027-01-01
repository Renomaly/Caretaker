using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Everything in his bubble can be read: 4.5 is the least for text by the WCAG formula.</summary>
public class CaretakerColoursTests
{
    [Fact]
    public void WordsCanBeReadOnTheBubble()
    {
        foreach (var ink in new[] { CaretakerColours.Text, CaretakerColours.Warm, CaretakerColours.Muted, CaretakerColours.Faint }.Concat(Enum.GetValues<Tone>().Select(CaretakerColours.Of)))
        {
            Assert.InRange(Contrast(ink, CaretakerColours.Surface), 4.5, 21);
        }
    }

    [Fact]
    public void WordsCanBeReadOnHisButtonsAndField()
    {
        Assert.InRange(Contrast(CaretakerColours.Text, CaretakerColours.Surface3), 4.5, 21);
        Assert.InRange(Contrast(CaretakerColours.Muted, CaretakerColours.Surface2), 4.5, 21);
        Assert.InRange(Contrast(CaretakerColours.OnAccent, CaretakerColours.Accent), 4.5, 21);
        Assert.InRange(Contrast(CaretakerColours.OnAccent, CaretakerColours.AccentHover), 4.5, 21);
    }

    private static double Contrast(Vector4 a, Vector4 b)
    {
        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
    }

    private static double Luminance(Vector4 c) => (0.2126 * Linear(c.X)) + (0.7152 * Linear(c.Y)) + (0.0722 * Linear(c.Z));

    private static double Linear(double c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
}
