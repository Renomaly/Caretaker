using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>
/// Whether the pointer pats Caretaker's head: back and forth over his roof, with no button held. Passing over him, or
/// resting there, isn't a pat.
/// </summary>
public sealed class CaretakerPats
{
    // How far one stroke goes at least, how long it may take, and how long he enjoys the last one, in his own units and seconds.
    private const float Stroke = 0.45f, Slowest = 0.7f, Lingers = 0.8f;
    private const int Strokes = 3;

    // When he says something about it, and how long without any until it starts anew.
    private const float First = 4, Second = 10, Forgets = 20;

    private float? turnedAt;
    private float reach;
    private int way;
    private int strokes;
    private float sinceStroke = float.MaxValue;
    private float patted;
    private int remarks;

    /// <summary>Gets a value indicating whether he's being patted.</summary>
    public bool Going => strokes >= Strokes && sinceStroke < Lingers;

    /// <summary>Follows the pointer.</summary>
    /// <param name="pointer">Where it is from the middle of his feet, right and up, in his own units. Null while it isn't on him or holds a button.</param>
    /// <param name="seconds">How long ago that was asked last.</param>
    /// <returns>Which remark is due now, 0 or 1, or null for none.</returns>
    public int? Follow(Vector2? pointer, float seconds)
    {
        sinceStroke = Math.Min(sinceStroke + seconds, float.MaxValue);
        if (sinceStroke > Forgets)
        {
            (patted, remarks) = (0, 0);
        }

        if (pointer is { X: > -3.2f and < 3.2f, Y: > 5.4f and < 11 } at)
        {
            Stroked(at.X);
        }
        else
        {
            turnedAt = null;
            way = 0;
        }

        if (sinceStroke > Slowest && !Going)
        {
            strokes = 0;
        }

        if (!Going)
        {
            return null;
        }

        patted += seconds;
        if (remarks < 2 && patted >= (remarks == 0 ? First : Second))
        {
            return remarks++;
        }

        return null;
    }

    // A stroke counts once it's long enough and goes the other way than the last one.
    private void Stroked(float x)
    {
        if (turnedAt is not { } from)
        {
            (turnedAt, reach, way) = (x, x, 0);
            return;
        }

        if (way == 0 ? Math.Abs(x - from) >= Stroke : (x - reach) * way <= -Stroke)
        {
            way = way == 0 ? Math.Sign(x - from) : -way;
            strokes = sinceStroke > Slowest && !Going ? 1 : strokes + 1;
            (reach, sinceStroke) = (x, 0);
        }
        else if (way != 0 && (x - reach) * way > 0)
        {
            reach = x;
        }
    }
}
