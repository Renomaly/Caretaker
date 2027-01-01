using Dalamud.Interface.ManagedFontAtlas;

namespace Renomaly.Caretaker;

/// <summary>
/// His typefaces for a bubble that's larger or smaller than it comes, so that its letters are as sharp as ever. They're made
/// in the background once the bubble keeps a size, for one size at a time.
/// </summary>
/// <param name="atlas">The plugin's own fonts, which <paramref name="body"/> is from.</param>
/// <param name="body">His typeface for <see cref="CaretakerFace.Body"/>, which lends these its Japanese letters and the game's symbols.</param>
public sealed class CaretakerSizedFonts(IFontAtlas atlas, IFontHandle body) : IDisposable
{
    // How long the bubble has to keep a size, in milliseconds: while the wheel turns, nothing is made.
    private const long Rests = 400;

    private IFontHandle[] handles = [];
    private int made = 100;
    private int wanted = 100;
    private long since;

    /// <summary>Writes with one of them until it's disposed of.</summary>
    /// <param name="face">The typeface.</param>
    /// <param name="size">How large the bubble is, 1 for as it comes.</param>
    /// <returns>What to dispose of, or null when there's none of this size, or not yet.</returns>
    public IDisposable? Push(CaretakerFace face, float size)
    {
        var percent = (int)MathF.Round(size * 100);
        if (percent != wanted)
        {
            (wanted, since) = (percent, Environment.TickCount64);
        }

        if (percent != made)
        {
            if (percent == 100 || Environment.TickCount64 - since < Rests)
            {
                return null;
            }

            Make(percent);
        }

        // All or none, or some words would be sharp and others not.
        return handles.Length > 0 && handles.All(h => h.Available) ? handles[(int)face].Push() : null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var handle in handles)
        {
            handle.Dispose();
        }

        handles = [];
    }

    private void Make(int percent)
    {
        made = percent;
        using (atlas.SuppressAutoRebuild())
        {
            Dispose();
            handles = [.. CaretakerFonts.Faces.Select(f => atlas.NewDelegateFontHandle(toolkit =>
            {
                toolkit.OnPreBuild(tk => tk.Font = CaretakerFonts.AddLetters(tk, f.File, f.Size * percent / 100));
                toolkit.OnPostBuild(tk => tk.CopyGlyphsAcrossFonts(tk.GetFont(body), tk.Font, missingOnly: true));
            }))];
        }
    }
}
