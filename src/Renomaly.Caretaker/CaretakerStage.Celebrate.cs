using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Renomaly.Caretaker;

/// <summary>
/// Caretaker shares what happens to the player (Renomaly, 2026-12-27: "All of them!"): it dances for a win, has a kind word for
/// a loss, and tips its roof at the first harvest. While it's out, or by itself for a player who has it bring their
/// reminders. Otherwise it waits until it's called.
/// </summary>
public sealed partial class CaretakerStage
{
    // How often it looks, and how long it stays once it has said it, when it came by itself.
    private const float LooksEvery = 1;
    private const float StaysFor = 14;

    // How long "I tip my roof to you!" takes to say.
    private const float LastWords = 1.3f;

    private static readonly Vector4[] SparkColours = [new(1, 0.75f, 0.38f, 1), new(1, 0.92f, 0.7f, 1), new(0.42f, 0.93f, 0.72f, 1)];

    private float untilLook;

    // It came by itself for this, and how long ago it had said it.
    private CaretakerReply? cheer;
    private float cheered;

    // Where each shower of sparks started.
    private readonly Vector2?[] showers = new Vector2?[JoySparks.Starts.Count];

    /// <summary>Gets a value indicating whether it tells the player a result itself as soon as it's known, so there's no need for a pop-up.</summary>
    public bool TellsResults => host.Settings.Shown && ((phase == Phase.Here && host.Window.Place is not null) || MayCome);

    /// <summary>Notices what has happened, and says so when it can. Called every frame.</summary>
    private void Notice(float seconds)
    {
        untilLook -= seconds;
        if (untilLook <= 0)
        {
            untilLook = LooksEvery;
            host.LookForNews();
        }

        if (Unseen)
        {
            host.ForgetNews();
        }

        if (cheer is not null)
        {
            if (!ReferenceEquals(errand, cheer))
            {
                cheer = null;
            }
            else if (Heard && (cheered += seconds) > StaysFor)
            {
                cheer = null;
                BroughtIt();
            }
        }

        if (!host.HasNews)
        {
            return;
        }

        if (phase == Phase.Here && errand is null && !typing && !carried && flight is null && looking is null && (reply is null || Said))
        {
            Cheer();
        }
        else if (MayCome)
        {
            var (says, about) = host.ShareNews();
            (cheer, cheered) = (says, 0);
            Bring(says, about);
        }
    }

    // Says what has happened since it was here last, or gives false when nothing has.
    private bool Cheer()
    {
        if (!host.HasNews)
        {
            return false;
        }

        var (says, about) = host.ShareNews();
        light.Clear();
        asked = about;
        Say(says);
        return true;
    }

    // Its mood shows while it speaks. The roof goes up with its last words, which say so.
    private CaretakerAct? Feels(CaretakerReply now) => now.Mood switch
    {
        null => null,
        CaretakerAct.Dance or CaretakerAct.Comfort or CaretakerAct.TipRoof when !Look.Moving => now.Mood,
        _ when !Look.Moving => null,
        CaretakerAct.Dance when speaking < CaretakerMotion.DanceSeconds => CaretakerAct.Dance,
        CaretakerAct.TipRoof when speaking - now.Says.Seconds is > -LastWords and < CaretakerMotion.TipSeconds - LastWords => CaretakerAct.TipRoof,
        CaretakerAct.Pat when speaking < now.Says.Seconds + 2.5f => CaretakerAct.Pat,
        CaretakerAct.Scarf when speaking < now.Says.Seconds + 1.5f => CaretakerAct.Scarf,
        CaretakerAct.Job or CaretakerAct.Shy or CaretakerAct.Water or CaretakerAct.Sold or CaretakerAct.Star or CaretakerAct.Lantern or CaretakerAct.Peekaboo or CaretakerAct.Sneeze or CaretakerAct.Inspect
            when speaking < CaretakerSkits.Seconds(now.Mood.Value, now.Job) => now.Mood,
        CaretakerAct.Comfort when speaking < now.Says.Seconds + 2 => CaretakerAct.Comfort,
        _ => null,
    };

    private void DrawJoy()
    {
        if (!Look.Moving || phase != Phase.Here || looking is not null || reply is not { Mood: CaretakerAct.Dance } || speaking > JoySparks.Starts[^1] + JoySparks.Lasting)
        {
            Array.Clear(showers);
            return;
        }

        var draw = Front(drawnIn);
        var unit = CaretakerPlace.Unit * Own;
        for (var shower = 0; shower < showers.Length; shower++)
        {
            if (speaking < JoySparks.Starts[shower])
            {
                continue;
            }

            var from = showers[shower] ??= place.Feet + art.Flame;
            for (var i = 0; i < JoySparks.Count; i++)
            {
                if (JoySparks.At(shower, i, speaking) is not { } spark)
                {
                    continue;
                }

                var (at, size, colour) = (from + (spark.From * unit), spark.Size * unit, SparkColours[spark.Colour]);
                draw.AddCircleFilled(at, size * 3, ImGui.GetColorU32(colour with { W = 0.12f * spark.Light }), 16);
                draw.AddCircleFilled(at, size * 1.8f, ImGui.GetColorU32(colour with { W = 0.3f * spark.Light }), 14);
                draw.AddCircleFilled(at, size, ImGui.GetColorU32(Vector4.Lerp(colour, Vector4.One, 0.35f) with { W = spark.Light }), 12);
            }
        }
    }
}
