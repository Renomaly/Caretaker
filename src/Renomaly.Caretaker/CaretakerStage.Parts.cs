using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;

namespace Renomaly.Caretaker;

/// <content>The small parts of his bubble.</content>
public sealed partial class CaretakerStage
{
    // Ends a window also after a fault in it, so that the fault stays his and the other windows are drawn as always.
    private readonly struct Ending : IDisposable
    {
        public void Dispose() => ImGui.End();
    }

    // What ImGui draws itself in his windows: the field for questions, and where the keyboard is.
    private static StylePushed PushStyle() => new(
        ImRaii.PushColor(ImGuiCol.Text, CaretakerColours.Text)
            .Push(ImGuiCol.TextDisabled, CaretakerColours.Faint)
            .Push(ImGuiCol.TextSelectedBg, CaretakerColours.Accent with { W = 0.35f })
            .Push(ImGuiCol.NavHighlight, CaretakerColours.Accent),
        ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 0f).Push(ImGuiStyleVar.FrameRounding, 18 * Scale));

    private readonly record struct StylePushed(ImRaii.ColorDisposable Colours, ImRaii.StyleDisposable Shapes) : IDisposable
    {
        public void Dispose()
        {
            Shapes.Dispose();
            Colours.Dispose();
        }
    }

    // One of the game's pictures, with round corners.
    private void DrawPicture(uint icon, Vector2 at, float side)
    {
        var draw = ImGui.GetWindowDrawList();
        var round = Math.Min(11 * Scale, (4 * Scale) + (side / 8));
        if (icon == 0)
        {
            draw.AddRectFilled(at, at + new Vector2(side), ImGui.GetColorU32(CaretakerColours.Surface2), round);
            return;
        }

        // Half a point in from its edge, or the other side of the picture would show there.
        var picture = textures.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrEmpty();
        var half = new Vector2(0.5f) / Vector2.Max(picture.Size, Vector2.One);
        draw.AddImageRounded(picture.Handle, at, at + new Vector2(side), half, Vector2.One - half, ImGui.GetColorU32(Vector4.One), round);
    }

    private static void Rule(Vector2 at, float width) =>
        ImGui.GetWindowDrawList().AddLine(at, at + new Vector2(width, 0), ImGui.GetColorU32(CaretakerColours.Border), Scale);

    private static void LightRow(Vector2 min, Vector2 max)
    {
        var out8 = new Vector2(8 * Scale, 0);
        ImGui.GetWindowDrawList().AddRectFilled(min - out8, max + out8, ImGui.GetColorU32(CaretakerColours.Surface with { W = 0.6f }), 10 * Scale);
    }

    // Around what the keyboard is on.
    private static void Outline(Vector2 min, Vector2 max, float rounding)
    {
        if (ImGui.GetIO().NavVisible && ImGui.IsItemFocused())
        {
            var gap = new Vector2(2.5f * Scale);
            ImGui.GetWindowDrawList().AddRect(min - gap, max + gap, ImGui.GetColorU32(ImGuiCol.NavHighlight), rounding + gap.X, ImDrawFlags.None, 2 * Scale);
        }
    }

    private static void DrawIcon(FontAwesomeIcon icon, Vector2 middle, float height, uint colour)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var glyph = icon.ToIconString();
        var size = ImGui.CalcTextSize(glyph) * (height / ImGui.GetFontSize());
        ImGui.GetWindowDrawList().AddText(UiBuilder.IconFont, height, middle - (size / 2), colour, glyph);
    }
}
