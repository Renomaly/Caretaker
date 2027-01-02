using System.Text.Json.Nodes;

namespace Renomaly.Caretaker;

/// <summary>What a plugin with Caretaker tells the others about itself, once a second and whenever it changes.</summary>
/// <param name="Id">The plugin's internal name.</param>
/// <param name="Title">What players call it.</param>
public sealed record CaretakerCard(string Id, string Title)
{
    /// <summary>The way plugins talk to each other in this version. One more whenever an older one couldn't follow.</summary>
    public const int Speaks = 1;

    /// <summary>The oldest way this version still understands.</summary>
    public const int Understands = 1;

    /// <summary>Which Caretaker this is. One more with everything that changes him, so that the newest shows himself.</summary>
    public const int Newest = 18;

    /// <summary>Gets which Caretaker it has.</summary>
    public int Version { get; init; } = Newest;

    /// <summary>Gets the way it talks.</summary>
    public int Protocol { get; init; } = Speaks;

    /// <summary>Gets the oldest way it understands.</summary>
    public int Oldest { get; init; } = Understands;

    /// <summary>Gets a value indicating whether it's the one that shows him, also while he's in the window.</summary>
    public bool Holds { get; init; }

    /// <summary>Gets a value indicating whether it shows him right now, out of the window.</summary>
    public bool Out { get; init; }

    /// <summary>Gets a value indicating whether it can show him. After a fault in him it can't, and another one does.</summary>
    public bool Able { get; init; } = true;

    /// <summary>Gets a value indicating whether something has happened to the player that he hasn't spoken of yet.</summary>
    public bool News { get; init; }

    /// <summary>Gets the name of its window, as ImGui knows it.</summary>
    public string Window { get; init; } = string.Empty;

    /// <summary>Gets the name of the window it's set up in, or null.</summary>
    public string? SetUp { get; init; }

    /// <summary>Gets what the player chose for him, as this plugin knows it.</summary>
    public CaretakerChoices Choices { get; init; } = new();

    /// <summary>Gets it as text.</summary>
    public string Write() => new JsonObject
    {
        ["id"] = Id,
        ["title"] = Title,
        ["version"] = Version,
        ["protocol"] = Protocol,
        ["oldest"] = Oldest,
        ["holds"] = Holds,
        ["out"] = Out,
        ["able"] = Able,
        ["news"] = News,
        ["window"] = Window,
        ["choices"] = Choices.Write(),
    }.With("setup", SetUp).ToJsonString();

    /// <summary>Gets the text that says a plugin is gone.</summary>
    /// <param name="id">The plugin's internal name.</param>
    public static string Goodbye(string id) => new JsonObject { ["id"] = id, ["gone"] = true }.ToJsonString();

    /// <summary>Reads what a plugin said.</summary>
    /// <param name="text">The text.</param>
    /// <param name="gone">Whether it said goodbye.</param>
    /// <returns>Its card, or null for a text that isn't one.</returns>
    public static CaretakerCard? Read(string text, out bool gone)
    {
        gone = false;
        if (Parcel.Open(text) is not { } from || from.Words("id") is not { Length: > 0 } id)
        {
            return null;
        }

        gone = from.Is("gone");
        return new CaretakerCard(id, from.Words("title") ?? id)
        {
            Version = from.Whole("version"),
            Protocol = from.Whole("protocol"),
            Oldest = from.Whole("oldest"),
            Holds = from.Is("holds"),
            Out = from.Is("out"),
            Able = from.Is("able", true),
            News = from.Is("news"),
            Window = from.Text("window"),
            SetUp = from.Words("setup"),
            Choices = from["choices"] is JsonObject choices ? CaretakerChoices.Read(choices) : new(),
        };
    }
}
