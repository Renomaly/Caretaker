using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace Renomaly.Caretaker;

/// <summary>Writes words and icons. Every size is at 100% UI scale, counted from its upper left corner.</summary>
/// <param name="look">What has the typefaces.</param>
/// <param name="draw">What to draw on.</param>
/// <param name="origin">The upper left corner on the screen.</param>
internal sealed class CaretakerPen(ICaretakerLook look, ImDrawListPtr draw, Vector2 origin)
{
    private readonly float scale = ImGuiHelpers.GlobalScale;

    /// <summary>Gets a place as one on the screen.</summary>
    public Vector2 At(float x, float y) => origin + (new Vector2(x, y) * scale);

    /// <summary>Gets how wide words are.</summary>
    public float Width(CaretakerFace face, string text)
    {
        using var with = look.Push(face);
        return WidthNow(text);
    }

    /// <summary>Draws words on a line of a height, and returns where they end.</summary>
    public float Write(CaretakerFace face, float x, float top, float line, Vector4 ink, string text)
    {
        using var with = look.Push(face);
        var at = At(x, top + ((line - (ImGui.GetTextLineHeight() / scale)) / 2));
        draw.AddText(new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), ImGui.GetColorU32(ink), text);
        return x + WidthNow(text);
    }

    /// <summary>Shortens words that don't fit, with three dots.</summary>
    public string Fit(CaretakerFace face, string text, float width)
    {
        using var with = look.Push(face);
        if (WidthNow(text) <= width)
        {
            return text;
        }

        var kept = text.Length;
        while (kept > 1 && WidthNow(text[..kept].TrimEnd() + "…") > width)
        {
            kept--;
        }

        return text[..kept].TrimEnd() + "…";
    }

    /// <summary>Gets words on as many lines as they need.</summary>
    public IReadOnlyList<string> Wrap(CaretakerFace face, string text, float width)
    {
        using var with = look.Push(face);
        if (WidthNow(text) <= width)
        {
            return [text];
        }

        List<string> lines = [];
        var line = string.Empty;
        foreach (var word in text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && WidthNow(longer) > width)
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
    public void Icon(FontAwesomeIcon icon, float x, float y, float size, Vector4 ink)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var glyph = icon.ToIconString();
        var drawn = ImGui.CalcTextSize(glyph) * (size * scale / ImGui.GetFontSize());
        draw.AddText(UiBuilder.IconFont, size * scale, At(x, y) - (drawn / 2), ImGui.GetColorU32(ink), glyph);
    }

    private float WidthNow(string text) => text.Length == 0 ? 0 : ImGui.CalcTextSize(text).X / scale;
}
