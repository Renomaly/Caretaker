namespace Renomaly.Caretaker;

/// <summary>The typefaces in his bubble.</summary>
public enum CaretakerFace
{
    /// <summary>Everything that's read.</summary>
    Body,

    /// <summary>Buttons and the names of rows.</summary>
    Strong,

    /// <summary>Notes.</summary>
    Note,

    /// <summary>Small buttons.</summary>
    NoteStrong,

    /// <summary>What he says.</summary>
    Speech,

    /// <summary>The names in what he says.</summary>
    SpeechStrong,
}

/// <summary>
/// What a plugin adds to his look, which is the same in all of them: see <see cref="CaretakerColours"/> and
/// <see cref="CaretakerFonts"/>.
/// </summary>
public interface ICaretakerLook
{
    /// <summary>Gets a value indicating whether pictures move.</summary>
    bool Moving { get; }

    /// <summary>
    /// Writes with one of his typefaces until it's disposed of. A plugin passes this on to its <see cref="CaretakerFonts"/>. One
    /// that has the same files in the same sizes already can use those, so they aren't in memory twice.
    /// </summary>
    /// <param name="face">The typeface.</param>
    IDisposable Push(CaretakerFace face);

    /// <summary>
    /// The same for a bubble that's larger or smaller. A plugin passes this on to its <see cref="CaretakerFonts"/> too, or to
    /// <see cref="CaretakerSizedFonts"/> when it has files of its own. Without that, his letters are stretched and look soft.
    /// </summary>
    /// <param name="face">The typeface.</param>
    /// <param name="size">How large the bubble is, 1 for as it comes.</param>
    IDisposable Push(CaretakerFace face, float size) => Push(face);
}
