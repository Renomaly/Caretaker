using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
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

    private void Rule(Vector2 at, float width) =>
        ImGui.GetWindowDrawList().AddLine(at, at + new Vector2(width, 0), ImGui.GetColorU32(Look.Border), Scale);

    private void LightRow(Vector2 min, Vector2 max)
    {
        var out8 = new Vector2(8 * Scale, 0);
        ImGui.GetWindowDrawList().AddRectFilled(min - out8, max + out8, ImGui.GetColorU32(Look.Surface with { W = 0.6f }), 10 * Scale);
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
