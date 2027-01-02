using System.Numerics;
using System.Text.Json.Nodes;

namespace Renomaly.Caretaker;

/// <summary>
/// What the player chose for Caretaker and told him. Every plugin keeps a copy, so that one alone has it too, and what was changed last
/// counts for all of them, each setting by itself.
/// </summary>
public sealed record CaretakerChoices
{
    /// <summary>Gets a value indicating whether he's shown.</summary>
    public bool Shown { get; init; } = true;

    /// <summary>Gets a value indicating whether he brings reminders himself.</summary>
    public bool Brings { get; init; }

    /// <summary>Gets a value indicating whether he dresses up for the game's yearly events.</summary>
    public bool Outfits { get; init; } = true;

    /// <summary>Gets how large he is, in percent.</summary>
    public int Size { get; init; } = 100;

    /// <summary>Gets the colour of his bubble, or null from a plugin whose Caretaker has no such choice yet, or not that colour.</summary>
    public CaretakerColour? Colour { get; init; } = CaretakerColour.Ocean;

    /// <summary>Gets a value indicating whether he stands there without his field for questions.</summary>
    public bool Quiet { get; init; }

    /// <summary>Gets where the player put his feet, or null for beside the window.</summary>
    public Vector2? At { get; init; }

    /// <summary>Gets where his own corner is, or null while he has none.</summary>
    public Vector2? Corner { get; init; }

    /// <summary>Gets what the player wants to be called, or null.</summary>
    public string? CalledBy { get; init; }

    /// <summary>Gets the player's favourite crop, or null.</summary>
    public string? FavouriteCrop { get; init; }

    /// <summary>Gets a value indicating whether he has told the player who he is. Once is enough for all plugins.</summary>
    public bool Met { get; init; }

    /// <summary>Gets when the player last changed one of them, in milliseconds since 1970, or 0 for never.</summary>
    public long ChangedAt { get; init; }

    /// <summary>Gets when the single settings were changed, as <see cref="ChoiceTimes"/> writes it, or null for all at the last change.</summary>
    public string? Times { get; init; }

    /// <summary>Gets a value indicating whether the player changed something before there was a time to note.</summary>
    public bool IsChosen => this with { Met = false, ChangedAt = 0, Times = null } != new CaretakerChoices();

    /// <summary>Gets what counts when two plugins have different ones.</summary>
    /// <param name="mine">What this plugin has.</param>
    /// <param name="theirs">What the other one has.</param>
    public static CaretakerChoices Newest(CaretakerChoices mine, CaretakerChoices theirs)
    {
        ArgumentNullException.ThrowIfNull(mine);
        ArgumentNullException.ThrowIfNull(theirs);
        return ChoiceTimes.Newest(mine, theirs) with { Met = mine.Met || theirs.Met };
    }

    /// <summary>Gets the same, with what differs from before changed now. Also with a clock that was put back that's later than what was there.</summary>
    /// <param name="now">What time it is.</param>
    /// <param name="before">How they were before.</param>
    public CaretakerChoices Changed(DateTimeOffset now, CaretakerChoices before)
    {
        ArgumentNullException.ThrowIfNull(before);
        return ChoiceTimes.Changed(this, before, Math.Max(now.ToUnixTimeMilliseconds(), before.ChangedAt + 1));
    }

    /// <summary>Says nothing of what's in it, as what the player told him about themselves never belongs in a log.</summary>
    public override string ToString() => nameof(CaretakerChoices);

    internal JsonObject Write() => new JsonObject
    {
        ["shown"] = Shown,
        ["brings"] = Brings,
        ["outfits"] = Outfits,
        ["size"] = Size,
        ["quiet"] = Quiet,
        ["met"] = Met,
        ["changed"] = ChangedAt,
    }.With("colour", Colour?.ToString()).With("at", Parcel.Of(At)).With("corner", Parcel.Of(Corner)).With("called", CalledBy).With("crop", FavouriteCrop).With("times", Times);

    internal static CaretakerChoices Read(JsonObject from) => new()
    {
        Shown = from.Is("shown", true),
        Brings = from.Is("brings"),
        Outfits = from.Is("outfits", true),
        Size = Math.Clamp(from.Whole("size", 100), CaretakerPlace.Smallest, CaretakerPlace.Largest),
        Colour = from.One<CaretakerColour>("colour"),
        Quiet = from.Is("quiet"),
        Met = from.Is("met"),
        At = from.Point("at"),
        Corner = from.Point("corner"),
        CalledBy = from.Words("called") is { Length: <= Memory.LongestName } name ? name : null,
        FavouriteCrop = from.Words("crop"),
        ChangedAt = from.Long("changed"),
        Times = from.Words("times"),
    };
}
