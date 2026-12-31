namespace Renomaly.Caretaker;

/// <summary>What Caretaker does by himself while nobody needs him: a little act now and then.</summary>
public sealed class CaretakerPastime
{
    /// <summary>How long nobody has to need him before the first one, and between two, in seconds.</summary>
    public const float First = 40, Between = 90;

    /// <summary>How long after its last word he inspects an answer, in seconds.</summary>
    public const float Inspects = 12;

    private static readonly CaretakerAct[] Acts = [CaretakerAct.Lantern, CaretakerAct.Peekaboo, CaretakerAct.Star, CaretakerAct.Sneeze];

    private float quiet;
    private float until = First;
    private float going;
    private int done;
    private bool inspected;

    /// <summary>Gets what he does, or null for nothing.</summary>
    public CaretakerAct? Act { get; private set; }

    /// <summary>Moves on.</summary>
    /// <param name="needed">Whether the player writes to him or carries him, or he has something to say or sleeps.</param>
    /// <param name="answered">Whether an answer of his is there to be read.</param>
    /// <param name="seconds">How long ago that was asked last.</param>
    public void Next(bool needed, bool answered, float seconds)
    {
        if (needed)
        {
            Reset();
            return;
        }

        if (Act is { } act)
        {
            going += seconds;
            if (going < CaretakerSkits.Seconds(act))
            {
                return;
            }

            Act = null;
        }

        // Each answer is inspected once.
        inspected &= answered;
        quiet += seconds;
        if (answered && !inspected && quiet >= Inspects)
        {
            (Act, going, inspected) = (CaretakerAct.Inspect, 0, true);
        }
        else if (quiet >= until)
        {
            (Act, going, until) = (Acts[done++ % Acts.Length], 0, quiet + Between);
        }
    }

    /// <summary>He's needed, so he stops at once and starts counting anew.</summary>
    public void Reset() => (Act, quiet, until, going, inspected) = (null, 0, First, 0, false);
}

/// <summary>Notices when Caretaker is shaken from side to side while he's carried.</summary>
public sealed class CaretakerShake
{
    // How fast it has to be, in his units a second, how often it has to turn around, and how long that counts, in seconds.
    private const float Fast = 25, Lasts = 1.2f;
    private const int Turns = 4;

    private readonly Queue<float> turns = new();
    private float now;
    private int way;

    /// <summary>Gets a value indicating whether he's dizzy from it.</summary>
    public bool Dizzy { get; private set; }

    /// <summary>Follows him.</summary>
    /// <param name="speed">How fast he's carried to the right, in his units a second.</param>
    /// <param name="seconds">How long ago that was asked last.</param>
    public void Follow(float speed, float seconds)
    {
        now += seconds;
        while (turns.TryPeek(out var first) && now - first > Lasts)
        {
            turns.Dequeue();
        }

        if (MathF.Abs(speed) < Fast || MathF.Sign(speed) == way)
        {
            return;
        }

        if (way != 0)
        {
            turns.Enqueue(now);
        }

        way = MathF.Sign(speed);
        Dizzy |= turns.Count >= Turns;
    }

    /// <summary>Starts anew.</summary>
    public void Reset()
    {
        turns.Clear();
        (now, way, Dizzy) = (0, 0, false);
    }
}
