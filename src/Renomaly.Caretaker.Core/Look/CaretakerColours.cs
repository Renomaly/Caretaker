using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>The colours that players can pick from for his bubble ("Maybe have a few colours that users can pick from for all plugins" and "Have lighter colours available as well", Renomaly, 2027-01-01).</summary>
public enum CaretakerColour
{
    /// <summary>Blue, as he comes.</summary>
    Ocean,

    /// <summary>Dark green.</summary>
    Forest,

    /// <summary>Wine red.</summary>
    Burgundy,

    /// <summary>Purple.</summary>
    Plum,

    /// <summary>Brown.</summary>
    Walnut,

    /// <summary>Light, like paper.</summary>
    Cream,

    /// <summary>Light blue.</summary>
    Sky,

    /// <summary>Light pink.</summary>
    Blossom,
}

/// <summary>
/// The colours in his bubble: the same in every plugin and beside every window ("he could have a standard appearance no matter
/// what window he's beside", Renomaly, 2027-01-01). Only the player changes them.
/// </summary>
public sealed class CaretakerColours
{
    private CaretakerColours(CaretakerColour colour, bool isLight) => (Colour, IsLight) = (colour, isLight);

    /// <summary>Gets the warm light of his lantern. It's also the colour of names on the dark bubbles.</summary>
    public static Vector4 Lamp { get; } = new(1, 0.851f, 0.627f, 1);

    /// <summary>Gets all that the player can pick from, in the order they're shown.</summary>
    public static IReadOnlyList<CaretakerColours> All { get; } =
    [
        new(CaretakerColour.Ocean, false)
        {
            Surface = Of(0x193B4B), Surface2 = Of(0x284F62), Surface3 = Of(0x2F596D),
            Border = Of(0x2A5266), Edge = Of(0x578EAA),
            Muted = Of(0xDBD9D4), Faint = Of(0xC0C0BD),
            Text = Vector4.One, Names = Lamp, Accent = Of(0xFFD766), AccentHover = Of(0xFFE59C), OnAccent = Of(0x0C1D26),
        },
        new(CaretakerColour.Forest, false)
        {
            Surface = Of(0x303F35), Surface2 = Of(0x3C4D3F), Surface3 = Of(0x445846),
            Border = Of(0x445846), Edge = Of(0x789873),
            Muted = Of(0xC0B5D3), Faint = Of(0xAAA2BB),
            Text = Vector4.One, Names = Lamp, Accent = Of(0xFFD766), AccentHover = Of(0xFFE59C), OnAccent = Of(0x18201A),
        },
        new(CaretakerColour.Burgundy, false)
        {
            Surface = Of(0x49232D), Surface2 = Of(0x613538), Surface3 = Of(0x6D3F3E),
            Border = Of(0x65393A), Edge = Of(0xAD705B),
            Muted = Of(0xD9C8AD), Faint = Of(0xC1B09A),
            Text = Vector4.One, Names = Lamp, Accent = Of(0xFFD766), AccentHover = Of(0xFFE59C), OnAccent = Of(0x251116),
        },
        new(CaretakerColour.Plum, false)
        {
            Surface = Of(0x38294B), Surface2 = Of(0x4C3B63), Surface3 = Of(0x56436F),
            Border = Of(0x503D67), Edge = Of(0x8C72B0),
            Muted = Of(0xD7D3E4), Faint = Of(0xBFBACB),
            Text = Vector4.One, Names = Lamp, Accent = Of(0xFFD766), AccentHover = Of(0xFFE59C), OnAccent = Of(0x1C1426),
        },
        new(CaretakerColour.Walnut, false)
        {
            Surface = Of(0x3B342C), Surface2 = Of(0x554939), Surface3 = Of(0x63533F),
            Border = Of(0x5A4C3B), Edge = Of(0xA98A62),
            Muted = Of(0xDCD8CE), Faint = Of(0xC3BFB6),
            Text = Vector4.One, Names = Lamp, Accent = Of(0xFFD766), AccentHover = Of(0xFFE59C), OnAccent = Of(0x1E1A16),
        },
        new(CaretakerColour.Cream, true)
        {
            Surface = Of(0xF7EFDF), Surface2 = Of(0xEBDFC6), Surface3 = Of(0xDDCDAC),
            Border = Of(0xD3C19E), Edge = Of(0xA08A62),
            Muted = Of(0x625340), Faint = Of(0x6C5C47),
            Text = Of(0x33291D), Names = Of(0x8A4B00),
            Accent = Of(0x7A4A1E), AccentHover = Of(0x8F5A28), OnAccent = Of(0xFFFFFF),
        },
        new(CaretakerColour.Sky, true)
        {
            Surface = Of(0xE6F0F7), Surface2 = Of(0xD2E2EE), Surface3 = Of(0xBBD2E2),
            Border = Of(0xB4CCDC), Edge = Of(0x5F8AA6),
            Muted = Of(0x435867), Faint = Of(0x516574),
            Text = Of(0x1B2C38), Names = Of(0x8A4B00),
            Accent = Of(0x1F5478), AccentHover = Of(0x2A678F), OnAccent = Of(0xFFFFFF),
        },
        new(CaretakerColour.Blossom, true)
        {
            Surface = Of(0xF9E9EC), Surface2 = Of(0xF0D5DB), Surface3 = Of(0xE4BFC8),
            Border = Of(0xDDB6C0), Edge = Of(0xB0707F),
            Muted = Of(0x6A4650), Faint = Of(0x74515C),
            Text = Of(0x3A1F28), Names = Of(0x8A4B00),
            Accent = Of(0x8A2F4E), AccentHover = Of(0xA03E5F), OnAccent = Of(0xFFFFFF),
        },
    ];

    /// <summary>Gets which one it is. Its name is what players read.</summary>
    public CaretakerColour Colour { get; }

    /// <summary>Gets a value indicating whether the bubble is light, with dark words.</summary>
    public bool IsLight { get; }

    /// <summary>Gets the colour of the bubble.</summary>
    public required Vector4 Surface { get; init; }

    /// <summary>Gets the colour of quiet controls on it.</summary>
    public required Vector4 Surface2 { get; init; }

    /// <summary>Gets the colour of those under the mouse.</summary>
    public required Vector4 Surface3 { get; init; }

    /// <summary>Gets the colour of thin lines.</summary>
    public required Vector4 Border { get; init; }

    /// <summary>Gets the colour around small buttons.</summary>
    public required Vector4 Edge { get; init; }

    /// <summary>Gets the colour of words.</summary>
    public required Vector4 Text { get; init; }

    /// <summary>Gets the colour of the names in what he says.</summary>
    public required Vector4 Names { get; init; }

    /// <summary>Gets the colour of notes.</summary>
    public required Vector4 Muted { get; init; }

    /// <summary>Gets the colour of the least important details.</summary>
    public required Vector4 Faint { get; init; }

    /// <summary>Gets the colour of the one main button.</summary>
    public required Vector4 Accent { get; init; }

    /// <summary>Gets that colour under the mouse.</summary>
    public required Vector4 AccentHover { get; init; }

    /// <summary>Gets the colour of words on it.</summary>
    public required Vector4 OnAccent { get; init; }

    /// <summary>Gets the colours of one that the player picked, or the ones he comes with for one that isn't there.</summary>
    /// <param name="colour">Which one.</param>
    public static CaretakerColours In(CaretakerColour colour) => All.FirstOrDefault(c => c.Colour == colour) ?? All[0];

    /// <summary>Gets the colour of a tone.</summary>
    /// <param name="tone">What something means for the player.</param>
    public Vector4 Of(Tone tone) => Of((tone, IsLight) switch
    {
        (Tone.Good, false) => 0x86E3B4,
        (Tone.Good, true) => 0x1E6B45,
        (Tone.Pending, false) => 0x93C5FA,
        (Tone.Pending, true) => 0x1F5C96,
        (Tone.Estimate, false) => 0xD2BEFF,
        (Tone.Estimate, true) => 0x6342A8,
        (Tone.Attention, false) => 0xFFAE78,
        (Tone.Attention, true) => 0x9A4A00,
        (Tone.Lost, false) => 0xFFA69C,
        (Tone.Lost, true) => 0xA8322A,
        (Tone.Pick, false) => 0xFFD766,
        (Tone.Pick, true) => 0x7A5600,
        (_, false) => 0xF6F1EA,
        (_, true) => 0x3A3128,
    });

    private static Vector4 Of(int colour) => new(((colour >> 16) & 255) / 255f, ((colour >> 8) & 255) / 255f, (colour & 255) / 255f, 1);
}
