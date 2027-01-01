using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>
/// The colours of his bubble: the same in every plugin and beside every window ("he could have a standard appearance no matter
/// what window he's beside", Renomaly, 2027-01-01). They are the ones he had beside EstateKeeper's pages in Mist's blue.
/// </summary>
public static class CaretakerColours
{
    /// <summary>Gets the colour of the bubble.</summary>
    public static Vector4 Surface { get; } = Of(0x193B4B);

    /// <summary>Gets the colour of quiet controls on it.</summary>
    public static Vector4 Surface2 { get; } = Of(0x284F62);

    /// <summary>Gets the colour of those under the mouse.</summary>
    public static Vector4 Surface3 { get; } = Of(0x2F596D);

    /// <summary>Gets the colour of thin lines.</summary>
    public static Vector4 Border { get; } = Of(0x2A5266);

    /// <summary>Gets the colour around small buttons.</summary>
    public static Vector4 Edge { get; } = Of(0x578EAA);

    /// <summary>Gets the colour of words.</summary>
    public static Vector4 Text { get; } = Vector4.One;

    /// <summary>Gets the colour of the names in what he says, and of the light of his lantern.</summary>
    public static Vector4 Warm { get; } = new(1, 0.851f, 0.627f, 1);

    /// <summary>Gets the colour of notes.</summary>
    public static Vector4 Muted { get; } = Of(0xDBD9D4);

    /// <summary>Gets the colour of the least important details.</summary>
    public static Vector4 Faint { get; } = Of(0xC0C0BD);

    /// <summary>Gets the gold of the one main button.</summary>
    public static Vector4 Accent { get; } = Of(0xFFD766);

    /// <summary>Gets that gold under the mouse.</summary>
    public static Vector4 AccentHover { get; } = Of(0xFFE59C);

    /// <summary>Gets the colour of words on it.</summary>
    public static Vector4 OnAccent { get; } = Of(0x0C1D26);

    /// <summary>Gets the colour of a tone.</summary>
    /// <param name="tone">What something means for the player.</param>
    public static Vector4 Of(Tone tone) => Of(tone switch
    {
        Tone.Good => 0x86E3B4,
        Tone.Pending => 0x93C5FA,
        Tone.Estimate => 0xD2BEFF,
        Tone.Attention => 0xFFAE78,
        Tone.Lost => 0xFFA69C,
        Tone.Pick => 0xFFD766,
        _ => 0xF6F1EA,
    });

    private static Vector4 Of(int colour) => new(((colour >> 16) & 255) / 255f, ((colour >> 8) & 255) / 255f, (colour & 255) / 255f, 1);
}
