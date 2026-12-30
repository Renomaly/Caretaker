using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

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

/// <summary>How the plugin he's in looks, so that his bubble belongs to the window he stands beside.</summary>
public interface ICaretakerLook
{
    /// <summary>Gets a value indicating whether pictures move.</summary>
    bool Moving { get; }

    /// <summary>Gets the colour of the bubble.</summary>
    Vector4 Surface { get; }

    /// <summary>Gets the colour of quiet controls on it.</summary>
    Vector4 Surface2 { get; }

    /// <summary>Gets the colour of those under the mouse.</summary>
    Vector4 Surface3 { get; }

    /// <summary>Gets the colour of thin lines.</summary>
    Vector4 Border { get; }

    /// <summary>Gets the colour of words.</summary>
    Vector4 Text { get; }

    /// <summary>Gets the colour of notes.</summary>
    Vector4 Muted { get; }

    /// <summary>Gets the colour of the least important details.</summary>
    Vector4 Faint { get; }

    /// <summary>Gets the colour of the one main button.</summary>
    Vector4 Accent { get; }

    /// <summary>Gets that colour under the mouse.</summary>
    Vector4 AccentHover { get; }

    /// <summary>Gets the colour of words on it.</summary>
    Vector4 OnAccent { get; }

    /// <summary>Gets the colour of a tone.</summary>
    /// <param name="tone">What something means for the player.</param>
    Vector4 Of(Tone tone);

    /// <summary>Pushes the look of the page he stands beside, until it's disposed of.</summary>
    IDisposable Push();

    /// <summary>Pushes the look of what's in a window, until it's disposed of.</summary>
    IDisposable PushContent();

    /// <summary>Gets what writes on a window. Its sizes are at 100% UI scale.</summary>
    /// <param name="draw">What to draw on.</param>
    /// <param name="origin">The upper left corner on the screen.</param>
    ICaretakerPen Pen(ImDrawListPtr draw, Vector2 origin);

    /// <summary>Draws a small button at the cursor.</summary>
    /// <param name="label">Its words, with an ID after "##".</param>
    /// <returns>Whether it was clicked.</returns>
    bool Chip(string label);

    /// <summary>Draws one of the game's pictures.</summary>
    /// <param name="icon">The game's number for it.</param>
    /// <param name="at">Its upper left corner on the screen.</param>
    /// <param name="side">How wide and tall it is there.</param>
    void DrawPicture(uint icon, Vector2 at, float side);
}

/// <summary>Writes words and icons. Every size is at 100% UI scale, counted from its upper left corner.</summary>
public interface ICaretakerPen
{
    /// <summary>Gets a place as one on the screen.</summary>
    Vector2 At(float x, float y);

    /// <summary>Gets how wide words are.</summary>
    float Width(CaretakerFace face, string text);

    /// <summary>Draws words on a line of a height, and returns where they end.</summary>
    float Write(CaretakerFace face, float x, float top, float line, Vector4 ink, string text);

    /// <summary>Shortens words that don't fit, with three dots.</summary>
    string Fit(CaretakerFace face, string text, float width);

    /// <summary>Gets words on as many lines as they need.</summary>
    IReadOnlyList<string> Wrap(CaretakerFace face, string text, float width);

    /// <summary>Draws a small icon in the middle of a spot.</summary>
    void Icon(FontAwesomeIcon icon, float x, float y, float size, Vector4 ink);
}
