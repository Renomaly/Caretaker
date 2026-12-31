using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>Caretaker as the plugin that shows him moves him. In the game that's <see cref="CaretakerStage"/>; a test has its own.</summary>
public interface ICaretakerFigure : IDisposable
{
    /// <summary>Gets a value indicating whether he's out of the window, or on his way.</summary>
    bool IsOut { get; }

    /// <summary>Gets the light of his lantern on this plugin's page.</summary>
    ICaretakerLantern Lantern { get; }

    /// <summary>Gets where the lantern's flame is on the screen.</summary>
    Vector2 Flame { get; }

    /// <summary>Gets what he says now, or null.</summary>
    CaretakerReply? Reply { get; }

    /// <summary>Gets what he wears.</summary>
    CaretakerSeason Wears { get; }

    /// <summary>Gets a value indicating whether he can come with a reminder.</summary>
    bool MayCome { get; }

    /// <summary>Gets a value indicating whether what he came to say is still what he says.</summary>
    bool Brings { get; }

    /// <summary>Gets a value indicating whether he has said all of it, and the player doesn't point at him.</summary>
    bool Heard { get; }

    /// <summary>Gets a value indicating whether he tells the player a result himself.</summary>
    bool TellsResults { get; }

    /// <summary>Gets what he covers of the screen with a reminder, or null.</summary>
    (Vector2 From, Vector2 To)? Covers { get; }

    /// <summary>Calls him out of the window, or sends him back.</summary>
    /// <param name="face">Where his face is on the screen.</param>
    void Toggle(Vector2 face);

    /// <summary>Has him go over to another window.</summary>
    /// <param name="face">Where his face is there, on the screen.</param>
    void ComeOver(Vector2 face);

    /// <summary>Tells where his face is in the window's header.</summary>
    /// <param name="face">The face's middle on the screen.</param>
    void FaceIs(Vector2 face);

    /// <summary>Sends him back into the window.</summary>
    void Leave();

    /// <summary>He's gone at once.</summary>
    void Vanish();

    /// <summary>He greets the player anew.</summary>
    void StartOver();

    /// <summary>Asks him something.</summary>
    /// <param name="words">The question.</param>
    void Ask(string words);

    /// <summary>Has him say something.</summary>
    /// <param name="next">What he says.</param>
    /// <param name="about">What's over it in small words.</param>
    void Tell(CaretakerReply next, string about = "");

    /// <summary>He introduces himself.</summary>
    /// <param name="from">Where he comes out of the set-up window, on the screen.</param>
    void Meet(Vector2 from);

    /// <summary>He comes out with a reminder.</summary>
    /// <param name="says">What he says.</param>
    /// <param name="about">What it's about, in small words over it.</param>
    void Bring(CaretakerReply says, string about);

    /// <summary>The reminder reads how things are by now.</summary>
    /// <param name="says">What it says now.</param>
    void Reword(CaretakerReply says);

    /// <summary>The reminder is over.</summary>
    void BroughtIt();

    /// <summary>He wears what fits the time of the year, if the player wants that.</summary>
    void Dress();

    /// <summary>Another plugin shows him, so nothing of his needs to stay in memory here. Called every frame then.</summary>
    void Rest();

    /// <summary>Draws him. Called every frame.</summary>
    void Draw();
}

/// <summary>The light of his lantern on one plugin's page.</summary>
public interface ICaretakerLantern
{
    /// <summary>Gets what's lit.</summary>
    IReadOnlyCollection<string> Lights { get; }

    /// <summary>Gets what the pointer is on in the bubble.</summary>
    IReadOnlyList<string> Pointed { get; }

    /// <summary>Gets a value indicating whether he's carried, so that the page says what's under the pointer.</summary>
    bool Seeks { get; }

    /// <summary>Gets or sets what finds something under the pointer in another plugin's window.</summary>
    Func<CaretakerFind?>? Elsewhere { get; set; }

    /// <summary>Lights things up, if they aren't yet.</summary>
    /// <param name="keys">What the page calls them.</param>
    void Show(IReadOnlyList<string> keys);

    /// <summary>Says what shines more than the rest.</summary>
    /// <param name="keys">What the page calls it.</param>
    void Point(IReadOnlyList<string> keys);

    /// <summary>Puts the lights out.</summary>
    void Clear();

    /// <summary>Starts or stops looking for what's under the pointer.</summary>
    /// <param name="on">Whether he's carried.</param>
    void Seek(bool on);

    /// <summary>Gets what was under the pointer in this frame or the one before, for another plugin that draws him.</summary>
    CaretakerFind? FoundLately();

    /// <summary>Draws the sparks on their way from the lantern, over all windows.</summary>
    /// <param name="flame">Where the flame is on the screen.</param>
    void DrawSparksOver(Vector2 flame);
}
