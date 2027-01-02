using System.Globalization;

namespace Renomaly.Caretaker;

/// <summary>
/// When each of Caretaker's settings was last changed. A plugin that ran alone for a while and had its colour changed mustn't bring
/// back an old size with it (likely what DalamudQA saw on EstateKeeper 227, 2027-01-02: 99% became 90% by itself).
/// It's kept as a short text, such as "size:1798675200123", with only the ones that weren't changed at the last change of all.
/// </summary>
internal static class ChoiceTimes
{
    // Each setting: its name, what it is, and how another plugin's is taken over.
    private static readonly (string Name, Func<CaretakerChoices, object?> Of, Func<CaretakerChoices, CaretakerChoices, CaretakerChoices> Take)[] All =
    [
        ("shown", c => c.Shown, (to, from) => to with { Shown = from.Shown }),
        ("brings", c => c.Brings, (to, from) => to with { Brings = from.Brings }),
        ("outfits", c => c.Outfits, (to, from) => to with { Outfits = from.Outfits }),
        ("size", c => c.Size, (to, from) => to with { Size = from.Size }),
        ("colour", c => c.Colour, (to, from) => to with { Colour = from.Colour }),
        ("quiet", c => c.Quiet, (to, from) => to with { Quiet = from.Quiet }),
        ("at", c => c.At, (to, from) => to with { At = from.At }),
        ("corner", c => c.Corner, (to, from) => to with { Corner = from.Corner }),
        ("called", c => c.CalledBy, (to, from) => to with { CalledBy = from.CalledBy }),
        ("crop", c => c.FavouriteCrop, (to, from) => to with { FavouriteCrop = from.FavouriteCrop }),
    ];

    /// <summary>Gets what counts of two plugins' settings: of each, the one that was changed last.</summary>
    public static CaretakerChoices Newest(CaretakerChoices mine, CaretakerChoices theirs)
    {
        var (ours, others) = (Read(mine), Read(theirs));
        var counts = mine;
        foreach (var (name, of, take) in All)
        {
            // A plugin that doesn't know his colour sends none, and mustn't take the player's away.
            if (others[name] > ours[name] && !(name == "colour" && of(theirs) is null))
            {
                (counts, ours[name]) = (take(counts, theirs), others[name]);
            }
        }

        return Write(counts, ours, Math.Max(mine.ChangedAt, theirs.ChangedAt));
    }

    /// <summary>Gets the settings with the time noted for each that isn't as it was before.</summary>
    public static CaretakerChoices Changed(CaretakerChoices now, CaretakerChoices before, long at)
    {
        var times = Read(before);
        foreach (var (name, of, _) in All)
        {
            if (!Equals(of(now), of(before)))
            {
                times[name] = at;
            }
        }

        return Write(now, times, at);
    }

    private static CaretakerChoices Write(CaretakerChoices choices, Dictionary<string, long> times, long last)
    {
        var older = All.Where(s => times[s.Name] != last).Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.Name}:{times[s.Name]}"));
        return choices with { ChangedAt = last, Times = string.Join(',', older) is { Length: > 0 } text ? text : null };
    }

    // What isn't named was changed at the last change of all, as with an older Caretaker, which knows no other time.
    private static Dictionary<string, long> Read(CaretakerChoices choices)
    {
        var times = All.ToDictionary(s => s.Name, _ => choices.ChangedAt, StringComparer.Ordinal);
        foreach (var part in (choices.Times ?? string.Empty).Split(','))
        {
            if (part.Split(':') is [var name, var text] && times.ContainsKey(name) && long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var at))
            {
                times[name] = Math.Min(at, choices.ChangedAt);
            }
        }

        return times;
    }
}
