namespace CaretakerGuest;

/// <summary>What the pretend plugin adds to his look: his own typefaces.</summary>
/// <param name="fonts">His typefaces.</param>
public sealed class GuestLook(CaretakerFonts fonts) : ICaretakerLook
{
    /// <summary>Gets or sets a value indicating whether drawing him fails, to see that another plugin takes over.</summary>
    public bool Fails { get; set; }

    public bool Moving => true;

    public IDisposable Push(CaretakerFace face) => Fails ? throw new InvalidOperationException("The pretend plugin was asked to break him.") : fonts.Push(face);

    public IDisposable Push(CaretakerFace face, float size) => Fails ? Push(face) : fonts.Push(face, size);
}
