namespace Renomaly.Caretaker;

/// <summary>What Caretaker does by himself while nobody needs him: a little act now and then. Renomaly chose the times (2026-12-31).</summary>
/// <param name="random">What picks the times and the acts, or null for the usual one.</param>
public sealed class CaretakerPastime(Random? random = null)
{
    /// <summary>How long nobody has to need him before the first one, in seconds.</summary>
    public static readonly (float From, float To) First = (15, 20);

    /// <summary>How long it is from one to the next, in seconds.</summary>
    public static readonly (float From, float To) Between = (45, 90);

    /// <summary>How long he has to be out for a rare one, in seconds. It takes the place of the next usual one.</summary>
    public static readonly (float From, float To) Rare = (600, 1200);

    /// <summary>How long after its last word he inspects an answer, in seconds. That's his first one then.</summary>
    public const float Inspects = 12;

    // For an act that has no end of its own.
    private const float Lasts = 2.4f;

    private readonly Random random = random ?? Random.Shared;
    private float quiet;
    private float? until;
    private float? rare;
    private float going;
    private CaretakerAct? last;
    private CaretakerAct? lastRare;
    private bool inspected;

    /// <summary>Gets what he does now and then.</summary>
    public static IReadOnlyList<CaretakerAct> Usual { get; } = [CaretakerAct.Lantern, CaretakerAct.Peekaboo, CaretakerAct.Scarf];

    /// <summary>Gets what he does once in a while.</summary>
    public static IReadOnlyList<CaretakerAct> Special { get; } = [CaretakerAct.Star, CaretakerAct.Sneeze];

    /// <summary>Gets what he does, or null for nothing.</summary>
    public CaretakerAct? Act { get; private set; }

    /// <summary>Moves on.</summary>
    /// <param name="needed">Whether the player writes to him or carries him, or he has something to say or sleeps.</param>
    /// <param name="answered">Whether an answer of his is there to be read.</param>
    /// <param name="seconds">How long ago that was asked last.</param>
    public void Next(bool needed, bool answered, float seconds)
    {
        // Being needed doesn't put off a rare one, or a player who asks a lot would never see any. The next usual one can
        // be a while off, so it's due early enough for that.
        rare = (rare ?? Within((Rare.From, Rare.To - Between.To))) - seconds;
        if (needed)
        {
            Reset();
            return;
        }

        quiet += seconds;
        if (Act is { } act)
        {
            going += seconds;
            if (going < (CaretakerSkits.Seconds(act) ?? Lasts))
            {
                return;
            }

            Act = null;
        }

        // Each answer is inspected once.
        inspected &= answered;
        until ??= Within(First);
        if (answered && !inspected && quiet >= Inspects)
        {
            inspected = true;
            Do(CaretakerAct.Inspect);
        }
        else if (quiet >= until && rare <= 0)
        {
            rare = null;
            Do((lastRare = Other(Special, lastRare)).Value);
        }
        else if (quiet >= until)
        {
            Do((last = Other(Usual, last)).Value);
        }
    }

    /// <summary>The player is back after a while away, and he waves.</summary>
    public void Wave() => Do(CaretakerAct.Wave);

    /// <summary>He's needed, so he stops at once and starts counting anew.</summary>
    public void Reset() => (Act, quiet, until, going, inspected) = (null, 0, null, 0, false);

    private void Do(CaretakerAct act) => (Act, going, until) = (act, 0, quiet + Within(Between));

    // Never the same one twice in a row.
    private CaretakerAct Other(IReadOnlyList<CaretakerAct> acts, CaretakerAct? before)
    {
        List<CaretakerAct> others = [.. acts.Where(a => a != before)];
        return others[random.Next(others.Count)];
    }

    private float Within((float From, float To) times) => times.From + ((times.To - times.From) * random.NextSingle());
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
