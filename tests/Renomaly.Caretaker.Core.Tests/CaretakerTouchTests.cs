using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Caretaker's head pats and his sleep.</summary>
public class CaretakerTouchTests
{
    private const float Frame = 1 / 60f;
    private static readonly TimeOnly Night = new(23, 30), Day = new(15, 0);

    [Fact]
    public void Back_and_forth_over_his_roof_is_a_pat()
    {
        CaretakerPats pats = new();
        List<int> remarks = [];
        float? began = null;
        for (var i = 0; i < 60 * 15; i++)
        {
            if (pats.Follow(new Vector2(MathF.Sin(i * Frame * 9) * 1.2f, 7.5f), Frame) is { } said)
            {
                remarks.Add(said);
            }

            began ??= pats.Going ? i * Frame : null;
            Assert.True(pats.Going || began is null);
        }

        Assert.InRange(began ?? 0, 0.4f, 1.3f);

        // Two remarks and no more.
        Assert.Equal([0, 1], remarks);
        for (var i = 0; i < 60; i++)
        {
            pats.Follow(null, Frame);
        }

        Assert.False(pats.Going);
    }

    [Theory]
    [InlineData(0f, 7.5f, 0f)]
    [InlineData(1.2f, 3f, 9f)]
    [InlineData(0.15f, 7.5f, 9f)]
    [InlineData(1.2f, 7.5f, 1f)]
    public void Resting_there_or_moving_elsewhere_isnt(float wide, float high, float quick)
    {
        CaretakerPats pats = new();
        for (var i = 0; i < 60 * 8; i++)
        {
            Assert.Null(pats.Follow(new Vector2(MathF.Sin(i * Frame * quick) * wide, high), Frame));
            Assert.False(pats.Going);
        }
    }

    [Fact]
    public void Passing_over_him_isnt()
    {
        CaretakerPats pats = new();
        for (var i = 0; i < 40; i++)
        {
            pats.Follow(new Vector2(-3 + (i * 0.15f), 7), Frame);
            Assert.False(pats.Going);
        }
    }

    [Fact]
    public void Late_at_night_he_dozes_off_until_hes_needed()
    {
        CaretakerRest rest = new();
        Assert.False(Pass(rest, CaretakerRest.Quiet - 1, Night));
        Assert.False(rest.Dozes);
        Pass(rest, 2, Night);
        Assert.True(rest.Dozes);

        Assert.True(rest.Next(true, Night, Frame));
        Assert.True(rest.Wakes);
        Assert.False(rest.Dozes);
        Assert.False(rest.Next(true, Night, Frame));
        Pass(rest, 1, Night);
        Assert.False(rest.Wakes);
        Assert.False(rest.Dozes);
    }

    [Fact]
    public void By_day_he_stays_awake_and_in_the_morning_he_wakes_by_himself()
    {
        CaretakerRest rest = new();
        Pass(rest, 600, Day);
        Assert.False(rest.Dozes);
        Pass(rest, 1, new TimeOnly(4, 59));
        Assert.True(rest.Dozes);
        Pass(rest, 1, new TimeOnly(5, 0));
        Assert.False(rest.Dozes);
        Assert.False(rest.Wakes);
    }

    [Theory]
    [InlineData(22, 59, false)]
    [InlineData(23, 0, true)]
    [InlineData(0, 0, true)]
    [InlineData(4, 59, true)]
    [InlineData(5, 0, false)]
    public void Late_is_from_eleven_to_five(int hour, int minute, bool late) => Assert.Equal(late, CaretakerRest.Late(new TimeOnly(hour, minute)));

    /// <summary>What he says about his scarf and a pat he does as well.</summary>
    [Theory]
    [InlineData("good job", CaretakerAct.Scarf)]
    [InlineData("pat", CaretakerAct.Pat)]
    [InlineData("can i pet you?", CaretakerAct.Pat)]
    [InlineData("dance", CaretakerAct.Dance)]
    [InlineData("i'm sad", CaretakerAct.Comfort)]
    [InlineData("tell me a joke", null)]
    public void His_moods_have_their_poses(string text, CaretakerAct? act) => Assert.Equal(act, CaretakerActs.Of(Chatter.Of(text)!.Mood));

    private static bool Pass(CaretakerRest rest, float seconds, TimeOnly now)
    {
        var woke = false;
        for (var t = 0f; t < seconds; t += 0.25f)
        {
            woke |= rest.Next(false, now, 0.25f);
        }

        return woke;
    }
}
