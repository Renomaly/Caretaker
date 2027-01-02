using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>The plugin that shows Caretaker: its windows, what it knows, and what the player chose.</summary>
public interface ICaretakerHost
{
    /// <summary>Gets the plugin's name, as he says it.</summary>
    string Name { get; }

    /// <summary>Gets what the player chose for him.</summary>
    ICaretakerSettings Settings { get; }

    /// <summary>Gets the plugin's colours, typefaces and controls.</summary>
    ICaretakerLook Look { get; }

    /// <summary>Gets the window he stands beside.</summary>
    ICaretakerWindow Window { get; }

    /// <summary>Gets the window the plugin is set up in, where he introduces himself, or null when it has none.</summary>
    ICaretakerWindow? SetUp { get; }

    /// <summary>Gets a value indicating whether the player is in a duty or in a fight, so he doesn't come by himself.</summary>
    bool Busy { get; }

    /// <summary>Gets a value indicating whether the game shows the player as away from the keyboard. He waves when they're back.</summary>
    bool Away { get; }

    /// <summary>Gets a value indicating whether something has happened to the player that he hasn't spoken of yet.</summary>
    bool HasNews { get; }

#if TEST_COMMANDS
    /// <summary>Gets what lets a test use his controls without the mouse, or null. No published build has it.</summary>
    ICaretakerTests? Tests { get; }

#endif
    /// <summary>
    /// Says whether a question is one for this plugin. Asked while another plugin with Caretaker runs too, and
    /// for a question about homes while EstateKeeper isn't installed. It looks at
    /// nothing but the words and changes nothing, because another plugin may answer.
    /// </summary>
    /// <param name="words">The question, as the player wrote it.</param>
    CaretakerClaim Claim(string words);

    /// <summary>Answers a question.</summary>
    /// <param name="words">The question, as the player wrote it.</param>
    CaretakerReply To(string words);

    /// <summary>The player spoke with him about himself or themselves, which he answers without the plugin. "Yes" no longer goes on from the small talk before it.</summary>
    void Interrupt();

    /// <summary>Finds a crop by its name, for the player's favourite one.</summary>
    /// <param name="name">What the player wrote, in small letters and with some names as one word, such as "oldworld figs". Best compared without spaces.</param>
    /// <returns>Its name in the plural, such as "Old World Figs", or null when the plugin knows no such crop.</returns>
    string? CropCalled(string name);

    /// <summary>Gets what he says when he's called.</summary>
    CaretakerReply Greeting();

    /// <summary>Gets what he says when something went wrong while he looked something up or did what he was asked.</summary>
    /// <param name="error">What went wrong.</param>
    CaretakerReply Failed(Exception error);

    /// <summary>Explains the thing that he was dropped on.</summary>
    /// <param name="tip">What its tooltip says, or null without one.</param>
    /// <param name="key">What the page calls it, or null.</param>
    CaretakerReply Explain(string? tip, string? key);

    /// <summary>Forgets what was asked, once he has gone back.</summary>
    void Forget();

    /// <summary>Looks whether something has happened to the player. Called about once a second.</summary>
    void LookForNews();

    /// <summary>Gets what he says to everything that has happened, and what's over it in small words. After that it's no news any more.</summary>
    (CaretakerReply Says, string About) ShareNews();

    /// <summary>Drops the news without telling it.</summary>
    void ForgetNews();
}

/// <summary>
/// What the player chose for Caretaker and told him. The plugin keeps it, on the player's computer only, and gets what was
/// changed in another one.
/// </summary>
public interface ICaretakerSettings : IMemoryKept
{
    /// <summary>Gets or sets a value indicating whether he's shown. Without him only the bubble with the field for questions comes.</summary>
    bool Shown { get; set; }

    /// <summary>Gets or sets a value indicating whether he brings reminders himself, in place of the pop-ups.</summary>
    bool Brings { get; set; }

    /// <summary>Gets or sets a value indicating whether he dresses up while one of the game's yearly events runs.</summary>
    bool Outfits { get; set; }

    /// <summary>Gets or sets how large he is, in percent of how he comes.</summary>
    int Size { get; set; }

    /// <summary>Gets or sets the colour of his bubble.</summary>
    CaretakerColour Colour { get; set; }

    /// <summary>Gets or sets a value indicating whether he has told the player who he is.</summary>
    bool Met { get; set; }

    /// <summary>Gets or sets a value indicating whether he stands there without his field for questions, until he's clicked.</summary>
    bool Quiet { get; set; }

    /// <summary>Gets or sets when one of these was last changed, in milliseconds since 1970. Only the shared code sets it.</summary>
    long ChangedAt { get; set; }

    /// <summary>Gets or sets when the single ones were changed, or null. Only the shared code reads and sets it, and it's kept as it is.</summary>
    string? ChangeTimes { get; set; }

    /// <summary>Keeps what was changed.</summary>
    void Save();
}

/// <summary>A window that Caretaker stands beside.</summary>
public interface ICaretakerWindow
{
    /// <summary>Gets its name, as ImGui knows it.</summary>
    string Name { get; }

    /// <summary>Gets its upper left corner on the screen, where it was drawn last.</summary>
    Vector2 At { get; }

    /// <summary>Gets where it is, or null while it's closed.</summary>
    (Vector2 At, Vector2 Size)? Place { get; }

    /// <summary>Gets the game's window around it, or null when it was taken out of that.</summary>
    (Vector2 At, Vector2 Size)? Screen { get; }

    /// <summary>Gets a value indicating whether it's in use.</summary>
    bool IsFocused { get; }
}

#if TEST_COMMANDS
/// <summary>Lets a test find his controls and use them without the mouse. Only in QA and Dev builds, which are never published.</summary>
public interface ICaretakerTests
{
    /// <summary>A control that is clicked.</summary>
    /// <param name="id">Its stable name.</param>
    /// <param name="clicked">Set to true when a test presses it.</param>
    /// <param name="value">What it says now, or null.</param>
    void Press(string id, ref bool clicked, string? value = null);

    /// <summary>A text field.</summary>
    /// <param name="id">Its stable name.</param>
    /// <param name="text">Replaced when a test types in it.</param>
    /// <param name="entered">Set to true when the test also presses Enter.</param>
    /// <param name="maxLength">The field's own limit.</param>
    void Text(string id, ref string text, ref bool entered, int maxLength);
}
#endif
