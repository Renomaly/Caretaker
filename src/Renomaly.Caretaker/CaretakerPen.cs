using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace Renomaly.Caretaker;

/// <summary>Writes words and icons. Every size is at 100% UI scale and for a bubble as it comes, counted from its upper left corner.</summary>
/// <param name="look">What has the typefaces.</param>
/// <param name="draw">What to draw on.</param>
/// <param name="origin">The upper left corner on the screen.</param>
/// <param name="size">How large the bubble is, 1 for as it comes.</param>
internal sealed class CaretakerPen(ICaretakerLook look, ImDrawListPtr draw, Vector2 origin, float size)
{
    private readonly float scale = ImGuiHelpers.GlobalScale * size;

    /// <summary>Gets a place as one on the screen.</summary>
    public Vector2 At(float x, float y) => origin + (new Vector2(x, y) * scale);

    /// <summary>Gets how wide words are.</summary>
    public float Width(CaretakerFace face, string text)
    {
        using var with = Letters(look, face, size);
        return WidthNow(text, with.Zoom);
    }

    /// <summary>Draws words on a line of a height, and returns where they end.</summary>
    public float Write(CaretakerFace face, float x, float top, float line, Vector4 ink, string text)
    {
        using var with = Letters(look, face, size);
        var at = At(x, top + ((line - (ImGui.GetFontSize() * with.Zoom / scale)) / 2));
        draw.AddText(ImGui.GetFont(), ImGui.GetFontSize() * with.Zoom, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), ImGui.GetColorU32(ink), text);
        return x + WidthNow(text, with.Zoom);
    }

    /// <summary>Shortens words that don't fit, with three dots.</summary>
    public string Fit(CaretakerFace face, string text, float width)
    {
        using var with = Letters(look, face, size);
        if (WidthNow(text, with.Zoom) <= width)
        {
            return text;
        }

        var kept = text.Length;
        while (kept > 1 && WidthNow(text[..kept].TrimEnd() + "…", with.Zoom) > width)
        {
            kept--;
        }

        return text[..kept].TrimEnd() + "…";
    }

    /// <summary>Gets words on as many lines as they need.</summary>
    public IReadOnlyList<string> Wrap(CaretakerFace face, string text, float width)
    {
        using var with = Letters(look, face, size);
        if (WidthNow(text, with.Zoom) <= width)
        {
            return [text];
        }

        List<string> lines = [];
        var line = string.Empty;
        foreach (var word in text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && WidthNow(longer, with.Zoom) > width)
            {
                lines.Add(line);
                longer = word;
            }

            line = longer;
        }

        lines.Add(line);
        return lines;
    }

    /// <summary>Draws a small icon in the middle of a spot.</summary>
    public void Icon(FontAwesomeIcon icon, float x, float y, float height, Vector4 ink)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var glyph = icon.ToIconString();
        var drawn = ImGui.CalcTextSize(glyph) * (height * scale / ImGui.GetFontSize());
        draw.AddText(UiBuilder.IconFont, height * scale, At(x, y) - (drawn / 2), ImGui.GetColorU32(ink), glyph);
    }

    /// <summary>
    /// Takes a typeface for a bubble of a size. Where the plugin has none that large, or not yet, the letters it has are drawn
    /// larger or smaller.
    /// </summary>
    /// <param name="look">What has the typefaces.</param>
    /// <param name="face">The typeface.</param>
    /// <param name="size">How large the bubble is.</param>
    public static Lent Letters(ICaretakerLook look, CaretakerFace face, float size)
    {
        var with = look.Push(face, size);
        if (size == 1)
        {
            return new Lent(with, 1);
        }

        // Ones that were made for this size are on a half pixel, and drawn as they are.
        var zoom = CaretakerFonts.Line(face) * ImGuiHelpers.GlobalScale * size / ImGui.GetFontSize();
        return new Lent(with, MathF.Abs(zoom - 1) < 0.03f ? 1 : zoom);
    }

    private float WidthNow(string text, float zoom) => text.Length == 0 ? 0 : ImGui.CalcTextSize(text).X * zoom / scale;

    /// <summary>A typeface until it's disposed of.</summary>
    /// <param name="Font">The typeface.</param>
    /// <param name="Zoom">How many times larger its letters are to be drawn.</param>
    public readonly record struct Lent(IDisposable Font, float Zoom) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => Font.Dispose();
    }
}
