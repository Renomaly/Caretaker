using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Caretaker's little acts, with what he holds, and when he does them.</summary>
public class CaretakerSkitsTests
{
    private const float Frame = 1 / 60f, Scale = 23.3f;

    public static TheoryData<CaretakerAct, int> Every()
    {
        TheoryData<CaretakerAct, int> every = [];
        foreach (var act in Enum.GetValues<CaretakerAct>().Where(a => CaretakerSkits.Seconds(a) is not null))
        {
            every.Add(act, 0);
        }

        foreach (var job in CaretakerSkits.KnownJobs)
        {
            every.Add(CaretakerAct.Job, job);
        }

        // It thinks, and its chimney smokes.
        every.Add(CaretakerAct.Think, 0);
        return every;
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void Each_is_drawn_from_its_start_to_its_end(CaretakerAct act, int job)
    {
        CaretakerFigure figure = new(CaretakerFigureTests.Model());
        CaretakerMotion motion = new();
        var held = false;
        for (var i = 0; i < 420; i++)
        {
            motion.Move(new CaretakerCue(act) { Job = job }, Frame);
            if (i % 14 != 0)
            {
                continue;
            }

            var props = motion.Props;
            held |= props is not null;
            figure.Build(motion.Pose, default, Scale, props);
            Assert.InRange(figure.Corners.Length, 1_000, ushort.MaxValue / 2);
            Assert.Equal(0, figure.Triangles.Length % 3);
            foreach (var corner in figure.Corners)
            {
                Assert.InRange(corner.At.X, -9 * Scale, 6.5f * Scale);
                Assert.InRange(corner.At.Y, -13 * Scale, 1.7f * Scale);
            }
        }

        var has = act is CaretakerAct.Job or CaretakerAct.Think or CaretakerAct.Star or CaretakerAct.Water or CaretakerAct.Sold;
        Assert.Equal(has, held);
        Assert.True(act == CaretakerAct.Think || motion.Props is null, "It's put away at the end.");
    }

    [Fact]
    public void Every_job_with_lines_has_a_pose_and_a_class_has_its_jobs()
    {
        Assert.All(JobLines.Known, job => Assert.NotNull(CaretakerSkits.Seconds(CaretakerAct.Job, job)));
        Assert.Equal(Hand(19), Hand(1));
        Assert.Equal(Hand(27), Hand(26));
        Assert.NotEqual(Hand(19), Hand(27));
        Assert.All(["Bastion", "Zephyr"], job => Assert.NotNull(CaretakerSkits.OfComing(job)!.Props!(2)!.Hand));
        Assert.Null(CaretakerSkits.Seconds(CaretakerAct.Job, 999));

        static Vector3[] Hand(int job) => CaretakerSkits.Of(CaretakerAct.Job, job)!.Props!(2)!.Hand!.Points;
    }

    [Fact]
    public void The_chimney_smokes_once_more_with_the_answer_and_goes()
    {
        CaretakerMotion motion = new();
        Pass(motion, CaretakerAct.Think, 0.3f);
        Assert.Null(motion.Props);
        Pass(motion, CaretakerAct.Think, 0.6f);
        Assert.NotNull(motion.Props?.Head);
        Pass(motion, CaretakerAct.Talk, 0.8f);
        Assert.NotNull(motion.Props?.Head);
        Pass(motion, CaretakerAct.Talk, 0.6f);
        Assert.Null(motion.Props);

        Pass(motion, CaretakerAct.Think, 0.9f);
        motion.Settle(new CaretakerCue(CaretakerAct.Wait));
        Assert.Null(motion.Props);
    }

    [Fact]
    public void A_new_job_is_a_new_act()
    {
        CaretakerMotion motion = new();
        motion.Move(new CaretakerCue(CaretakerAct.Job) { Job = 19 }, 0.2f);
        Assert.True(motion.Since > 0.15f);
        motion.Move(new CaretakerCue(CaretakerAct.Job) { Job = 24 }, Frame * 1.01f);
        Assert.InRange(motion.Since, 0, 0.04f);
    }

    [Fact]
    public void Left_alone_he_does_something_now_and_then()
    {
        CaretakerPastime pastime = new();
        List<(CaretakerAct Act, float At)> did = [];
        for (var i = 0; i < 60 * 330; i++)
        {
            var before = pastime.Act;
            pastime.Next(false, false, Frame);
            if (pastime.Act is { } act && act != before)
            {
                did.Add((act, i * Frame));
            }
        }

        Assert.Equal([CaretakerAct.Lantern, CaretakerAct.Peekaboo, CaretakerAct.Star, CaretakerAct.Sneeze], did.Select(d => d.Act));
        Assert.Equal(CaretakerPastime.First, did[0].At, 0.1f);
        Assert.All(did.Zip(did.Skip(1)), two => Assert.InRange(two.Second.At - two.First.At, CaretakerPastime.Between, CaretakerPastime.Between + 8));
    }

    [Fact]
    public void He_stops_at_once_when_hes_needed_and_inspects_an_answer_once()
    {
        CaretakerPastime pastime = new();
        Wait(CaretakerPastime.First + 1, false);
        Assert.NotNull(pastime.Act);
        pastime.Next(true, false, Frame);
        Assert.Null(pastime.Act);

        Wait(CaretakerPastime.Inspects - 1, true);
        Assert.Null(pastime.Act);
        Wait(2, true);
        Assert.Equal(CaretakerAct.Inspect, pastime.Act);
        Wait(15, true);
        Assert.Null(pastime.Act);

        void Wait(float seconds, bool answered)
        {
            for (var i = 0; i < seconds * 60; i++)
            {
                pastime.Next(false, answered, Frame);
            }
        }
    }

    [Theory]
    [InlineData(40f, 14f, true)]
    [InlineData(40f, 3f, false)]
    [InlineData(10f, 14f, false)]
    public void Only_quick_shaking_makes_him_dizzy(float fast, float often, bool dizzy)
    {
        CaretakerShake shake = new();
        for (var i = 0; i < 120; i++)
        {
            shake.Follow(fast * MathF.Sin(i * Frame * often), Frame);
        }

        Assert.Equal(dizzy, shake.Dizzy);
        shake.Reset();
        Assert.False(shake.Dizzy);
    }

    [Theory]
    [InlineData("i love you")]
    [InlineData("you're cute")]
    public void Kind_words_make_him_shy(string says) =>
        Assert.Equal(CaretakerAct.Shy, CaretakerActs.Of(Chatter.Of(says)!.Mood));

    private static void Pass(CaretakerMotion motion, CaretakerAct act, float seconds)
    {
        for (var i = 0; i < seconds * 60; i++)
        {
            motion.Move(new CaretakerCue(act), Frame);
        }
    }
}
