namespace Renomaly.Caretaker;

/// <summary>When Caretaker dozes off: late at night on the player's clock, once nobody has needed him for a while.</summary>
public sealed class CaretakerRest
{
    /// <summary>How long nobody has to need him, in seconds.</summary>
    public const float Quiet = 180;

    /// <summary>How long he's startled when he's woken, in seconds.</summary>
    public const float Startled = 0.75f;

    private float quiet;
    private float woken = float.MaxValue;

    /// <summary>Gets a value indicating whether he's asleep.</summary>
    public bool Dozes { get; private set; }

    /// <summary>Gets a value indicating whether he was woken just now.</summary>
    public bool Wakes => woken < Startled;

    /// <summary>Whether that's late enough: from 11 PM until 5 AM.</summary>
    /// <param name="now">The player's time of day.</param>
    public static bool Late(TimeOnly now) => now.Hour is >= 23 or < 5;

    /// <summary>Moves on.</summary>
    /// <param name="needed">Whether the player points at him or writes to him, or he has something to say.</param>
    /// <param name="now">The player's time of day.</param>
    /// <param name="seconds">How long ago that was asked last.</param>
    /// <returns>Whether he woke up just now.</returns>
    public bool Next(bool needed, TimeOnly now, float seconds)
    {
        woken = Math.Min(woken + seconds, float.MaxValue);
        quiet = needed ? 0 : quiet + seconds;
        var (before, late) = (Dozes, Late(now));

        // Morning lets him wake by himself, without a start.
        Dozes = !needed && late && (Dozes || quiet >= Quiet);
        if (!before || !needed)
        {
            return false;
        }

        woken = 0;
        return true;
    }

    /// <summary>He's called or carried, so he's wide awake.</summary>
    public void Reset() => (quiet, woken, Dozes) = (0, float.MaxValue, false);
}
