using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Caretaker in the size the player wants (Renomaly, 2026-12-29).</summary>
public class CaretakerSizeTests
{
    private static readonly (Vector2 At, Vector2 Size) Screen = (Vector2.Zero, new(1920, 1080));

    public static TheoryData<float, float> Sizes()
    {
        TheoryData<float, float> sizes = [];
        for (var percent = CaretakerPlace.Smallest; percent <= CaretakerPlace.Largest; percent += CaretakerPlace.Notch)
        {
            foreach (var scale in new[] { 1f, 1.5f, 2f })
            {
                sizes.Add(scale, percent / 100f);
            }
        }

        return sizes;
    }

    /// <summary>Wherever it's put, all of it stays on the screen, however large it is.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void AllOfItStaysOnTheScreen(float scale, float size)
    {
        foreach (var put in new Vector2[] { new(-50, -50), new(0, 1080), new(1920, 0), new(4000, 4000), new(960, 540) })
        {
            var (from, to) = CaretakerPlace.Find(put, null, Screen, scale, 200, 0, size).Body(scale);
            Assert.True(from.X >= -1 && from.Y >= -1 && to.X <= 1921 && to.Y <= 1081, $"{put}: {from} to {to}");
        }
    }

    /// <summary>
    /// So does its bubble, at the top of the screen too, where there's no room over its head (DalamudQA, 2026-12-30: at 60% in
    /// the top left corner the bubble ran off the top).
    /// </summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void AllOfTheBubbleStaysOnTheScreen(float scale, float size)
    {
        foreach (var tall in new[] { 120 * scale, 300 * scale, 460 * scale })
        {
            foreach (var put in new Vector2[] { new(-50, -50), new(4000, -50), new(960, -50), new(960, 300) })
            {
                var place = CaretakerPlace.Find(put, null, Screen, scale, tall, 0, size);
                foreach (var (at, corner) in new[] { place.Bubble(scale), place.Alone(scale) })
                {
                    var from = at.Y - (tall * corner.Y);
                    Assert.True(from >= 0 && from + tall <= 1081, $"{put}, {tall} tall: {from} to {from + tall}");
                }

                // Its tail still points at Caretaker.
                Assert.True(!place.BubbleBeside || (place.TailEnd(scale) < place.Feet.Y && place.TailEnd(scale) > place.Body(scale).From.Y), $"{put}: tail at {place.TailEnd(scale)}");
            }
        }
    }

    /// <summary>A bubble that's taller than the screen keeps its lower end there, where the field is (DalamudQA, 2026-12-30).</summary>
    [Theory]
    [InlineData(2, 0.6f)]
    [InlineData(3, 1)]
    [InlineData(3, 1.6f)]
    public void TheFieldStaysOnTheScreenAtTheLargestScales(float scale, float size)
    {
        foreach (var put in new Vector2[] { new(-50, -50), new(960, 540), new(4000, 4000) })
        {
            var place = CaretakerPlace.Find(put, null, Screen, scale, 640 * scale, 0, size);

            Assert.InRange(place.Bubble(scale).At.Y, 60 * scale, 1080);
            Assert.InRange(place.Alone(scale).At.Y, 60 * scale, 1080 + scale);
        }
    }

    /// <summary>With room enough, the bubble is where it always was.</summary>
    [Fact]
    public void TheBubbleOnlyGoesLowerWhereItHasTo()
    {
        var place = CaretakerPlace.Find(new(960, 500), null, Screen, 1, 400);

        Assert.True(place.BubbleBeside);
        Assert.Equal(500 - 16, place.Bubble(1).At.Y);
        Assert.Equal(500 - 52, place.TailEnd(1));
    }

    /// <summary>Beside the window it's at home in every size, so it follows the window again.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void BesideTheWindowItIsAtHome(float scale, float size)
    {
        (Vector2 At, Vector2 Size) window = (new(100, 60), new(700, 600));
        var place = CaretakerPlace.Find(null, window, Screen, scale, 200, 0, size);

        Assert.True(CaretakerPlace.IsHome(place.Feet, window, Screen, scale, size));
        Assert.False(CaretakerPlace.IsHome(place.Feet + new Vector2(0, -400 * scale), window, Screen, scale, size));
    }

    /// <summary>Its bubble is as large as it is, but can always be read.</summary>
    [Theory]
    [InlineData(0.6f, 0.8f)]
    [InlineData(0.8f, 0.8f)]
    [InlineData(0.9f, 0.9f)]
    [InlineData(1, 1)]
    [InlineData(1.3f, 1.3f)]
    [InlineData(1.6f, 1.6f)]
    public void ItsBubbleGrowsWithIt(float size, float bubble) => Assert.Equal(bubble, CaretakerPlace.BubbleFor(size, 300, Screen.Size, 1));

    /// <summary>A long answer doesn't outgrow a small screen because Caretaker is large, but stays readable.</summary>
    [Fact]
    public void ItsBubbleStaysWithinSmallScreens()
    {
        Assert.InRange(CaretakerPlace.BubbleFor(1.6f, 500, new(1280, 720), 1), 1.2f, 1.408f);
        Assert.Equal(0.8f, CaretakerPlace.BubbleFor(1.6f, 900, new(1280, 720), 1));
        Assert.Equal(0.8f, CaretakerPlace.BubbleFor(0.6f, 900, new(1280, 720), 1));
    }

    /// <summary>With its bubble grown too, all of that is on the screen and next to it, wherever it's put.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void TheGrownBubbleStaysOnTheScreen(float scale, float size)
    {
        foreach (var units in new[] { 120f, 300, 460 })
        {
            foreach (var put in new Vector2?[] { new(-50, -50), new(4000, -50), new(960, 300), new(100, 1000), new(1800, 1000), null })
            {
                (Vector2 At, Vector2 Size) window = (new(100, 60), new(500, 600));
                var bubble = CaretakerPlace.BubbleAt(put, window, Screen, scale, units, 0, size);
                var tall = units * scale * bubble;
                var place = CaretakerPlace.Find(put, window, Screen, scale, tall, 0, size, bubble);
                var (at, corner) = place.Bubble(scale);
                var (from, paper) = (at - (new Vector2(366 * scale * bubble, tall) * corner), new Vector2(366 * scale * bubble, tall));
                var words = $"{put}, {units} tall at {bubble}: {from} to {from + paper}";
                Assert.True(from.Y >= -1 && from.Y + paper.Y <= 1081, words);
                Assert.True(from.X >= -1 && from.X + paper.X <= 1921, words);
                Assert.True(!place.BubbleBeside || (place.TailEnd(scale) < place.Feet.Y && place.TailEnd(scale) > place.Body(scale).From.Y), words);
            }
        }
    }

    /// <summary>
    /// In a small game window the bubble had no room on either side of a large Caretaker, and words were cut off (Curio,
    /// 2027-01-01). All of it is there now, next to Caretaker and not over it, wherever that stands.
    /// </summary>
    [Theory]
    [InlineData(1024, 768)]
    [InlineData(1090, 580)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void TheBubbleIsNeverCutOffInSmallGameWindows(float wide, float high)
    {
        (Vector2 At, Vector2 Size) screen = (new(30, 20), new(wide, high));
        List<string> faults = [];
        for (var percent = CaretakerPlace.Smallest; percent <= CaretakerPlace.Largest; percent += CaretakerPlace.Notch)
        {
            var size = percent / 100f;
            foreach (var units in new[] { 120f, 200, 300, 460 })
            {
                for (var x = 0f; x <= wide; x += 32)
                {
                    foreach (var y in new[] { 0, high / 2, high })
                    {
                        Check(new(30 + x, 20 + y), null);
                        Check(null, (new(30 + x - 300, 20 + (y / 4)), new(600, high / 2)));
                    }
                }

                void Check(Vector2? put, (Vector2 At, Vector2 Size)? window)
                {
                    var bubble = CaretakerPlace.BubbleAt(put, window, screen, 1, units, 0, size);
                    var paper = new Vector2(366, units) * bubble;
                    var place = CaretakerPlace.Find(put, window, screen, 1, paper.Y, 0, size, bubble);
                    var (at, corner) = place.Bubble(1);
                    var from = at - (paper * corner);
                    var (left, right) = place.Body(1);
                    var inside = from.X >= 29 && from.X + paper.X <= 31 + wide && from.Y >= 19 && from.Y + paper.Y <= 21 + high;
                    var stands = left.X >= 29 && right.X <= 31 + wide && left.Y >= 19 && right.Y <= 21 + high;
                    var clear = !place.BubbleBeside || from.X >= right.X || from.X + paper.X <= left.X;
                    if (!inside || !stands || !clear || bubble < CaretakerPlace.LeastBubble)
                    {
                        faults.Add($"{percent}%, put {put}, window {window}, {units} tall at {bubble}: bubble {from} to {from + paper}, body {left} to {right}");
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{faults.Count} faults, such as {string.Join("; ", faults.Take(3))}");
    }

    [Fact]
    public void ItGrowsFromItsFeet()
    {
        var (small, large) = (new CaretakerPlace(new(500, 800), false, false, false, Size: 0.6f).Body(1), new CaretakerPlace(new(500, 800), false, false, false, Size: 1.6f).Body(1));

        Assert.Equal((800f, 800f), (small.To.Y, large.To.Y));
        Assert.Equal(1.6f / 0.6f, (large.To.Y - large.From.Y) / (small.To.Y - small.From.Y), 3);
    }

    /// <summary>
    /// A large one stands beside the window wherever it did before its bubble grew with it. It went onto the page instead, and
    /// put down beside the window it didn't go with that (found after DalamudQA's check, 2027-01-02).
    /// </summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void ItStandsBesideTheWindowWhereItDidBefore(float scale, float size)
    {
        foreach (var wide in new[] { 560f, 900 })
        {
            foreach (var left in new[] { 0f, 100, 300, 510, 800, 1000, 1300 })
            {
                var window = (At: new Vector2(left, 140), Size: new Vector2(wide, 800));
                var before = CaretakerPlace.Find(null, window, Screen, scale, 0, 0, size).Feet;
                if (!Beside(before))
                {
                    continue;
                }

                foreach (var tall in new[] { 0f, 150, 450 })
                {
                    var bubble = CaretakerPlace.BubbleAt(null, window, Screen, scale, tall, 0, size);
                    var now = CaretakerPlace.Find(null, window, Screen, scale, 0, 0, size, bubble).Feet;
                    Assert.True(Beside(now), $"{window}, {tall} tall: at {now} with a bubble of {bubble}");
                    Assert.True(CaretakerPlace.IsHome(now, window, Screen, scale, size, bubble));
                }

                // Its feet are 82 from the window on its right, and 126 on its left, less the 12 it reaches over that.
                bool Beside(Vector2 feet) => MathF.Abs(feet.X - (left + wide + (((82 * size) - 12) * scale))) <= 1 || MathF.Abs(feet.X - (left - (((126 * size) - 12) * scale))) <= 1;
            }
        }
    }

    /// <summary>With the window in the middle of the screen, at the largest size: beside it, with a bubble that fits there.</summary>
    [Fact]
    public void TheBubbleIsSmallerRatherThanOverThePage()
    {
        var window = (new Vector2(510, 140), new Vector2(900, 800));
        var bubble = CaretakerPlace.BubbleAt(null, window, Screen, 1, 150, 0, 1.6f);
        Assert.Equal(1.2f, bubble, 0.001f);
        var place = CaretakerPlace.Find(null, window, Screen, 1, 150 * bubble, 0, 1.6f, bubble);
        Assert.True(place.Feet.X > 1410);
        Assert.True(CaretakerPlace.IsHome(place.Feet, window, Screen, 1, 1.6f, bubble));
    }
}
