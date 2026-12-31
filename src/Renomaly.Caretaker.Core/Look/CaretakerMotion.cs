using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>What Caretaker is doing.</summary>
public enum CaretakerAct
{
    /// <summary>It stands and watches the pointer.</summary>
    Wait,

    /// <summary>It jumps up, out of the window or back into it.</summary>
    Jump,

    /// <summary>It comes down.</summary>
    Fall,

    /// <summary>It lands and bounces a little.</summary>
    Land,

    /// <summary>The player carries it.</summary>
    Carried,

    /// <summary>The player has put it down: it lands with a small bounce and straightens itself.</summary>
    Settle,

    /// <summary>The player writes, and it listens.</summary>
    Listen,

    /// <summary>It turns to the page and looks something up.</summary>
    Think,

    /// <summary>It speaks.</summary>
    Talk,

    /// <summary>It speaks and holds its lantern towards what it speaks about.</summary>
    Show,

    /// <summary>It's glad to have the answer: a twirl with the lantern up high.</summary>
    Delight,

    /// <summary>It doesn't know, with a shrug.</summary>
    Unsure,

    /// <summary>The player has won, and it dances for joy.</summary>
    Dance,

    /// <summary>It's sorry with the player: a hand on its heart and its head to the side.</summary>
    Comfort,

    /// <summary>It tips its roof like a hat, with a bow.</summary>
    TipRoof,

    /// <summary>It has dozed off: its eyes are closed, and its lantern burns low.</summary>
    Doze,

    /// <summary>It was woken, with a start.</summary>
    Wake,

    /// <summary>It's patted on the head, and leans into that.</summary>
    Pat,

    /// <summary>It straightens its scarf, after a compliment.</summary>
    Scarf,

    /// <summary>It has settled in its own corner.</summary>
    Corner,

    /// <summary>It blows on its lantern: the flame dips and flares up again.</summary>
    Lantern,

    /// <summary>It pulls its roof over its eyes and peeks out.</summary>
    Peekaboo,

    /// <summary>It's shy after a compliment, and hides behind its lantern.</summary>
    Shy,

    /// <summary>It was shaken while it was carried, and wobbles.</summary>
    Dizzy,

    /// <summary>It sneezes, and its roof jumps.</summary>
    Sneeze,

    /// <summary>It inspects its answer, and nods gravely.</summary>
    Inspect,

    /// <summary>It polishes its lucky star.</summary>
    Star,

    /// <summary>It waters a plant.</summary>
    Water,

    /// <summary>It holds up a key, then a sign that says "SOLD".</summary>
    Sold,

    /// <summary>It twirls and comes out with what belongs to the player's new job.</summary>
    Job,

    /// <summary>It waves to the player, who is back.</summary>
    Wave,
}

/// <summary>What Caretaker does for a mood of his small talk.</summary>
public static class CaretakerActs
{
    /// <summary>Gets what he does while he says it, or null for as always.</summary>
    /// <param name="mood">How he says it.</param>
    public static CaretakerAct? Of(ChatMood mood) => mood switch
    {
        ChatMood.Dance => CaretakerAct.Dance,
        ChatMood.Comfort => CaretakerAct.Comfort,
        ChatMood.Pat => CaretakerAct.Pat,
        ChatMood.Scarf => CaretakerAct.Scarf,
        ChatMood.Shy => CaretakerAct.Shy,
        _ => null,
    };
}

/// <summary>What moves Caretaker at this moment.</summary>
/// <param name="Act">What it's doing.</param>
public readonly record struct CaretakerCue(CaretakerAct Act)
{
    /// <summary>Gets where the pointer is, seen from its face: right and down, 1 for as far as its eyes follow. Null for straight ahead.</summary>
    public Vector2? Pointer { get; init; }

    /// <summary>Gets how far the mouth is open for the letter it speaks, 0 to 1.</summary>
    public float Say { get; init; }

    /// <summary>Gets a value indicating whether the page is on its right, seen by the player. It's usually on its left.</summary>
    public bool PageOnRight { get; init; }

    /// <summary>Gets the game's number for the job that it strikes a pose for, with <see cref="CaretakerAct.Job"/>.</summary>
    public int Job { get; init; }

    /// <summary>Gets how fast it's carried across the screen, in the model's units a second. The lantern swings by it.</summary>
    public float Speed { get; init; }
}

/// <summary>
/// Moves Caretaker softly from what it did to what it does, and lets the lantern swing by its own weight. Only the time
/// counts, so it moves alike at any number of pictures a second.
/// </summary>
public sealed class CaretakerMotion
{
    /// <summary>How long a twirl takes, in seconds.</summary>
    public const float TwirlSeconds = 0.95f;

    /// <summary>How long a dance takes, in seconds: sixteen beats, of which it turns around for four.</summary>
    public const float DanceSeconds = 16 * Beat;

    /// <summary>How long it takes to tip its roof and put it back, in seconds.</summary>
    public const float TipSeconds = 2.3f;

    /// <summary>How long the bounce of a landing takes, in seconds.</summary>
    public const float LandSeconds = 0.42f;

    /// <summary>How long it takes to land where the player put it, and to straighten itself, in seconds.</summary>
    public const float SettleSeconds = 1.55f;

    // When the small bounce of that begins and ends.
    private const float BounceFrom = 0.13f, BounceTo = 0.41f;

    // How long it reads the page before it takes its hand to its chin.
    private const float Reads = 1.1f;

    private const float Step = 1 / 60f;
    private const float Beat = 0.4f;

    private static readonly CaretakerPose Rest = new();
    private static readonly CaretakerPose Jumping = Rest with { HandL = new(-3.1f, -0.9f, 4.9f), ElbowL = new(-2.75f, -0.5f, 3.3f), HandR = new(3.3f, -1.2f, 5f), ElbowR = new(2.6f, -0.6f, 3.2f), Smile = 1.4f, Wide = 1.1f, Tilt = -8, Stretch = 1.08f, Say = 0.8f, Spin = -24 };
    private static readonly CaretakerPose Falling = Rest with { HandL = new(-3.3f, -0.9f, 4.2f), ElbowL = new(-2.8f, -0.5f, 3f), HandR = new(3.5f, -1.2f, 4.4f), ElbowR = new(2.6f, -0.6f, 2.9f), Smile = 1.4f, Wide = 1.1f, Tilt = 5, Stretch = 1.05f, Say = 0.6f };
    private static readonly CaretakerPose Landing = Rest with { HandL = new(-2.9f, -0.9f, 1.4f), ElbowL = new(-2.6f, -0.4f, 1.6f), HandR = new(3.6f, -1.45f, 2.7f), ElbowR = new(2.6f, -0.6f, 2.1f), Open = 0.6f, Nod = 8, Stretch = 0.84f };
    private static readonly CaretakerPose Hanging = Rest with { HandL = new(-3f, -0.9f, 3.4f), ElbowL = new(-2.75f, -0.5f, 2.6f), HandR = new(3.5f, -1.3f, 3.6f), ElbowR = new(2.6f, -0.6f, 2.6f), Smile = 1.2f, Stretch = 1.06f, Say = 0.35f };
    private static readonly CaretakerPose Listening = Rest with { Look = new(-0.1f, -0.2f), Tilt = -4, Nod = 6 };
    private static readonly CaretakerPose Looking = Rest with { HandL = new(-3f, -1.3f, 2.9f), ElbowL = new(-2.85f, -0.5f, 1.9f), Look = new(-0.3f, -0.05f), Smile = 0.2f, Wide = 0.6f, Tilt = -7, Turn = -24, Light = 1.4f, Spin = -56 };
    private static readonly CaretakerPose Talking = Rest with { HandL = new(-2.95f, -1.6f, 2.5f), ElbowL = new(-2.7f, -0.7f, 1.7f), Tilt = 3 };
    private static readonly CaretakerPose TalkingOn = Rest with { HandL = new(-2.8f, -1.5f, 2f), ElbowL = new(-2.65f, -0.6f, 1.6f), Tilt = -3, Turn = -5 };
    private static readonly CaretakerPose Showing = Rest with { HandL = new(-4.05f, -1.5f, 3.5f), ElbowL = new(-2.85f, -0.8f, 2.55f), HandR = new(3.45f, -1.5f, 4.3f), ElbowR = new(2.7f, -0.7f, 2.8f), Look = new(-0.26f, 0.02f), Tilt = -3, Turn = -14, Light = 1.7f, Spin = -24 };
    private static readonly CaretakerPose ShowingRight = Rest with { HandR = new(4.1f, -1.5f, 4.2f), ElbowR = new(2.9f, -0.7f, 2.9f), Look = new(0.26f, 0.02f), Tilt = 3, Turn = 16, Light = 1.7f, Spin = 14 };
    private static readonly CaretakerPose Glad = Rest with { HandL = new(-2.9f, -0.9f, 1.9f), ElbowL = new(-2.45f, -0.4f, 1.75f), HandR = new(3.5f, -1.5f, 5.5f), ElbowR = new(2.75f, -0.7f, 3.2f), Smile = 1.5f, Wide = 1.15f, Tilt = -4, Light = 2.2f, Happy = true };
    private static readonly CaretakerPose Shrugging = Rest with { HandL = new(-3.35f, -1.5f, 2.75f), ElbowL = new(-2.75f, -0.5f, 1.75f), Look = new(-0.1f, -0.06f), Open = 0.92f, Smile = -0.25f, Wide = 0.75f, Tilt = 7, Light = 0.6f };

    private static readonly CaretakerPose DancingLeft = Rest with { HandL = new(-3.3f, -1.1f, 5.1f), ElbowL = new(-2.85f, -0.6f, 3.4f), HandR = new(3.5f, -1.5f, 3f), ElbowR = new(2.7f, -0.6f, 2.2f), Smile = 1.5f, Wide = 1.15f, Tilt = -11, Spin = -30, Aside = -0.75f, Light = 1.8f, Happy = true };
    private static readonly CaretakerPose DancingRight = Rest with { HandL = new(-3f, -1.2f, 1.6f), ElbowL = new(-2.6f, -0.5f, 1.7f), HandR = new(3.5f, -1.4f, 5.6f), ElbowR = new(2.8f, -0.7f, 3.3f), Smile = 1.5f, Wide = 1.15f, Tilt = 11, Spin = 14, Aside = 0.75f, Light = 2.2f, Happy = true };
    private static readonly CaretakerPose Cheering = Rest with { HandL = new(-3f, -1.1f, 5.3f), ElbowL = new(-2.8f, -0.6f, 3.5f), HandR = new(3.4f, -1.4f, 5.7f), ElbowR = new(2.75f, -0.7f, 3.4f), Smile = 1.6f, Wide = 1.2f, Light = 2.4f, Happy = true };
    private static readonly CaretakerPose Comforting = Rest with { HandL = new(-0.55f, -2.15f, 2.2f), ElbowL = new(-2.75f, -1.1f, 1.7f), Look = new(0, -0.05f), Open = 0.8f, Smile = 0.4f, Wide = 0.8f, Tilt = 9, Nod = 7, Light = 1.4f };
    private static readonly CaretakerPose Tipping = Rest with { ElbowL = new(-3.7f, -1.3f, 3.6f), Smile = 1.3f, Wide = 1.05f, Tilt = -5, Spin = -14, Light = 1.5f, Hold = 1 };

    // Approved by Renomaly as pictures (2026-12-31).
    private static readonly CaretakerPose Dozing = Rest with { HandL = new(-2.35f, -0.85f, 0.75f), ElbowL = new(-2.2f, -0.35f, 1.75f), HandR = new(3.15f, -1.5f, 3.25f), ElbowR = new(2.35f, -0.7f, 2f), Open = 0.1f, Smile = 0.5f, Wide = 0.7f, Tilt = 9, Nod = 13, Turn = 6, Light = 0, Stretch = 0.965f };
    private static readonly CaretakerPose Breathing = Dozing with { HandL = new(-2.35f, -0.85f, 0.85f), ElbowL = new(-2.2f, -0.35f, 1.8f), Tilt = 12, Nod = 16, Stretch = 1, Say = 0.2f };
    private static readonly CaretakerPose Startled = Rest with { HandL = new(-3.2f, -1, 3.3f), ElbowL = new(-2.8f, -0.5f, 2.5f), HandR = new(3.55f, -1.4f, 4.2f), ElbowR = new(2.7f, -0.6f, 2.8f), Look = new(0.05f, 0.08f), Open = 1.12f, Wide = 0.7f, Say = 0.45f, Tilt = -7, Nod = -5, Light = 1.9f, Stretch = 1.05f, Up = 0.25f };
    private static readonly CaretakerPose Patted = Rest with { HandL = new(-1.9f, -1.6f, 1.35f), ElbowL = new(-2.45f, -0.6f, 1.6f), HandR = new(3.4f, -1.5f, 3.35f), ElbowR = new(2.5f, -0.6f, 2.2f), Happy = true, Smile = 1.5f, Wide = 1.1f, Tilt = 10, Nod = 9, Light = 1.9f, Stretch = 0.93f };
    private static readonly CaretakerPose Straightening = Rest with { HandL = new(-1.15f, -2.2f, 2.75f), ElbowL = new(-2.8f, -1.2f, 1.9f), Look = new(0.2f, -0.16f), Open = 0.85f, Smile = 1.3f, Wide = 0.8f, Tilt = -7, Turn = 12, Nod = 7, Light = 1.6f };
    private static readonly CaretakerPose Settled = Rest with { HandL = new(-1.5f, -1.9f, 1.1f), ElbowL = new(-2.55f, -0.7f, 1.35f), HandR = new(3.15f, -1.6f, 3.3f), ElbowR = new(2.4f, -0.7f, 1.95f), Look = new(-0.05f, -0.04f), Open = 0.72f, Smile = 1.35f, Wide = 1.05f, Tilt = 5, Nod = 3, Light = 1.6f, Stretch = 0.92f, Spin = -16 };

    private CaretakerPose soft = Rest;
    private CaretakerAct act;
    private int job;
    private float since;
    private float untilBlink = 2.6f;
    private int blinks;
    private float hang;
    private float swinging;
    private float? handAt;
    private float left;

    // How long its chimney has been there, 0 for not at all, and how long it has known the answer since.
    private float chimney;
    private float known;

    /// <summary>Gets how it stands now.</summary>
    public CaretakerPose Pose { get; private set; } = Rest;

    /// <summary>Gets what it has with it now, or null for nothing but its lantern. It's made anew each time, so ask once for a picture.</summary>
    public CaretakerProps? Props =>
        CaretakerSkits.Of(act, job) is { Props: { } props } skit && since < skit.Seconds ? props(since)
        : chimney > 0 ? CaretakerSkits.Chimney(chimney, known)
        : null;

    /// <summary>Gets how long it has been doing what it does, in seconds.</summary>
    public float Since => since;

    /// <summary>Moves on.</summary>
    /// <param name="cue">What moves it.</param>
    /// <param name="seconds">How long ago it moved last.</param>
    public void Move(in CaretakerCue cue, float seconds)
    {
        if (cue.Act != act || cue.Job != job)
        {
            (act, job, since) = (cue.Act, cue.Job, 0);
        }

        // In equal steps, or the swing would depend on how fast the game runs. After a long stop it doesn't catch up.
        left += Math.Clamp(seconds, 0, 0.25f);
        while (left >= Step)
        {
            left -= Step;
            since += Step;
            Advance(cue);
        }
    }

    /// <summary>Stands as it should at once, for a player who wants no moving pictures.</summary>
    /// <param name="cue">What it does.</param>
    public void Settle(in CaretakerCue cue)
    {
        (act, job, since, hang, swinging) = (cue.Act, cue.Job, TwirlSeconds, 0, 0);
        (chimney, known) = (0, 0);
        soft = Target(cue);
        Pose = act == CaretakerAct.TipRoof ? Tipped : soft;
    }

    private void Advance(in CaretakerCue cue)
    {
        Smoke();
        var target = Target(cue);
        untilBlink -= Step;
        if (untilBlink < 0)
        {
            // Sometimes twice in a row, and never by the clock.
            blinks++;
            untilBlink = blinks % 4 == 0 ? 0.24f : 2.4f + (blinks * 0.618f % 1 * 2.6f);
        }

        if (untilBlink < 0.09f && !target.Happy)
        {
            target = target with { Open = 0.1f };
        }

        soft = CaretakerPose.Between(soft, target, Share(act == CaretakerAct.Doze ? 4 : 13), Share(act == CaretakerAct.Doze ? 6 : 26));

        var (sin, cos) = MathF.SinCos(soft.Spin * MathF.PI / 180);
        var hand = (soft.HandR.X * cos) - (soft.HandR.Y * sin);
        var speed = (handAt is { } before ? (hand - before) / Step : 0) + cue.Speed;
        handAt = hand;
        swinging += ((-hang * 60) - (swinging * 3.2f) - (Math.Clamp(speed, -14, 14) * 90)) * Step;
        hang += swinging * Step;
        if (MathF.Abs(hang) > 40)
        {
            (hang, swinging) = (Math.Clamp(hang, -40, 40), 0);
        }

        Pose = Hop(soft with { Swing = Math.Clamp(hang, -28, 28) });
    }

    // The chimney comes up while it thinks. With the answer it smokes once more, and goes.
    private void Smoke()
    {
        if (act == CaretakerAct.Think)
        {
            // It starts anew when it thinks again.
            chimney = known > 0 ? 0 : chimney;
            known = 0;
            chimney += since > CaretakerSkits.ChimneyFrom ? Step : 0;
        }
        else if (chimney > 0)
        {
            (chimney, known) = known + Step < CaretakerSkits.ChimneyStays && act is not (CaretakerAct.Carried or CaretakerAct.Jump) ? (chimney + Step, known + Step) : (0, 0);
        }
    }

    /// <summary>How much of the way is gone in one step, for how quickly it goes.</summary>
    private static float Share(float quick) => 1 - MathF.Exp(-Step * quick);

    private CaretakerPose Target(in CaretakerCue cue) => act switch
    {
        CaretakerAct.Jump => Jumping,
        CaretakerAct.Fall => Falling,
        CaretakerAct.Land when since < 0.17f => Landing,
        CaretakerAct.Land when since < 0.34f => Rest with { Stretch = 1.05f },
        CaretakerAct.Land => Rest with { Stretch = 0.98f },
        CaretakerAct.Settle => Straighten(),
        CaretakerAct.Carried => Hanging with { Say = cue.Say, Tilt = Math.Clamp(cue.Speed * 1.6f, -14, 14), Spin = Math.Clamp(cue.Speed * 2.5f, -30, 30) - 6 },
        CaretakerAct.Listen => Listening,
        CaretakerAct.Think => since < Reads ? Search(cue.PageOnRight) : CaretakerSkits.Pondering(since - Reads),
        CaretakerAct.Talk => ((int)(since / 0.67f) % 2 == 0 ? Talking : TalkingOn) with { Say = cue.Say },
        CaretakerAct.Show => (cue.PageOnRight ? ShowingRight : Showing) with { Say = cue.Say },
        CaretakerAct.Delight => Glad,
        CaretakerAct.Dance => Dance() with { Say = cue.Say },
        CaretakerAct.Comfort => Comforting with { Say = cue.Say, Tilt = since % 2.6f < 1.3f ? 9 : 5 },
        CaretakerAct.Doze => since % 4 < 2 ? Dozing : Breathing,
        CaretakerAct.Wake => Startled,
        CaretakerAct.Pat => (since % 0.9f < 0.45f ? Patted : Patted with { HandL = new(-1.9f, -1.6f, 1.45f), Tilt = -9, Nod = 8, Light = 2.1f, Stretch = 0.95f }) with { Say = cue.Say },
        CaretakerAct.Scarf => (since % 0.8f < 0.4f ? Straightening : Straightening with { HandL = new(-1.15f, -2.2f, 2.5f), Tilt = -3 }) with { Say = cue.Say },
        CaretakerAct.Corner => Cosy(cue.Pointer),
        CaretakerAct.TipRoof => Tip() with { Say = cue.Say },
        CaretakerAct.Unsure => ((int)(since / 1.33f) % 2 == 0 ? Shrugging : Shrugging with { HandL = new(-3.1f, -1.5f, 2.2f), Look = new(0.05f, 0), Tilt = -4 }) with { Say = cue.Say },
        _ when CaretakerSkits.Of(act, job) is { } skit => Play(skit, cue.Say),
        CaretakerAct.Job => Glad with { Say = cue.Say },
        _ => Watch(cue.Pointer),
    };

    // Its words come first where the act has its mouth open too.
    private CaretakerPose Play(CaretakerSkit skit, float say)
    {
        var pose = skit.Pose(since);
        return pose with { Say = Math.Max(pose.Say, say) };
    }

    /// <summary>It follows the pointer with its eyes, its head and a little with its body.</summary>
    private static CaretakerPose Watch(Vector2? pointer)
    {
        if (pointer is not { } at)
        {
            return Rest;
        }

        var (right, down) = (Math.Clamp(at.X, -1, 1), Math.Clamp(at.Y, -1, 1));
        return Rest with { Look = new(right * 0.32f, down * -0.26f), Turn = right * 30, Nod = down * 9, Spin = -10 + (right * 16) };
    }

    // Too comfortable to turn around for the pointer, it only follows that with its eyes and a little with its head.
    private CaretakerPose Cosy(Vector2? pointer)
    {
        var pose = Settled with { Stretch = since % 4 < 2 ? 0.92f : 0.94f };
        return pointer is { } at ? pose with { Look = new(Math.Clamp(at.X, -1, 1) * 0.28f, Math.Clamp(at.Y, -1, 1) * -0.2f), Turn = Math.Clamp(at.X, -1, 1) * 12 } : pose;
    }

    /// <summary>It turns to the page and reads it: down, then up again.</summary>
    private CaretakerPose Search(bool right)
    {
        var up = (int)(since / 0.55f) % 2 == 1;
        var pose = up ? Looking with { Look = new(-0.25f, 0.24f), Tilt = -2, Turn = -16 } : Looking;
        return right ? pose with { Look = pose.Look with { X = -pose.Look.X }, Tilt = -pose.Tilt, Turn = -pose.Turn, Spin = 40 } : pose;
    }

    // From side to side for eight beats, around in four with its arms up, and four to end.
    private CaretakerPose Dance()
    {
        var beat = (int)(since / Beat);
        return beat is >= 8 and < 12 || beat >= 15 ? Cheering : beat % 2 == 0 ? DancingLeft : DancingRight;
    }

    private static CaretakerPose Tipped => Tipping with { Hat = 1, Nod = 11, Happy = true };

    // Down, a small bounce, down again a little, then it sets its roof straight, stands up tall, and is itself again.
    private CaretakerPose Straighten() => since switch
    {
        < BounceFrom => Landing,
        < BounceTo => Rest with { HandL = new(-3.1f, -0.9f, 2.6f), ElbowL = new(-2.7f, -0.5f, 2.1f), HandR = new(3.5f, -1.4f, 3.5f), ElbowR = new(2.65f, -0.6f, 2.5f), Stretch = 1.05f, Tilt = 7, Open = 0.8f },
        < BounceTo + 0.12f => Landing with { Stretch = 0.93f, Tilt = 9 },
        < 0.8f => Tipping with { Tilt = 8, Smile = 0.2f, Light = 1, Nod = 3 },
        < 1.05f => Tipping with { Tilt = -6, Smile = 0.4f, Light = 1, Nod = 5 },
        < 1.35f => Rest with { Stretch = 1.05f, Nod = -5, Smile = 1.2f },
        _ => Rest,
    };

    // The hand goes up to the edge, lifts it with a bow, and puts it back.
    private CaretakerPose Tip() => since switch
    {
        < 0.35f => Tipping,
        < 1.5f => Tipped,
        < 1.95f => Tipping,
        _ => Rest with { Smile = 1.3f },
    };

    /// <summary>Adds the leaps: they have their own time, however softly the rest moves.</summary>
    private CaretakerPose Hop(in CaretakerPose pose)
    {
        if (act == CaretakerAct.Delight && since < TwirlSeconds)
        {
            return Around(pose, since / TwirlSeconds, 1.1f);
        }

        if (act == CaretakerAct.Job && CaretakerSkits.Of(act, job) is not null)
        {
            var part = Math.Clamp((since - CaretakerSkits.TwirlFrom) / CaretakerSkits.TwirlSeconds, 0, 1);
            return pose with { Spin = pose.Spin + (360 * part * part * (3 - (2 * part))) };
        }

        if (act == CaretakerAct.Settle && since is > BounceFrom and < BounceTo)
        {
            return pose with { Up = MathF.Sin((since - BounceFrom) / (BounceTo - BounceFrom) * MathF.PI) * 0.55f };
        }

        if (act != CaretakerAct.Dance || since >= DanceSeconds)
        {
            return pose;
        }

        var beat = since / Beat;
        return beat is >= 8 and < 12 ? Around(pose, (beat - 8) / 4, 1.3f) : pose with { Up = MathF.Sin(beat % 1 * MathF.PI) * 0.5f, Stretch = pose.Stretch * (1 - (0.06f * MathF.Cos(beat * MathF.Tau))) };
    }

    private static CaretakerPose Around(in CaretakerPose pose, float part, float high) =>
        pose with { Spin = pose.Spin + (360 * part * part * (3 - (2 * part))), Up = MathF.Sin(part * MathF.PI) * high };
}
