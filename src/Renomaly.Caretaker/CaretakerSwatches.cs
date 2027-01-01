using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace Renomaly.Caretaker;

/// <summary>The row of round colours in a plugin's settings that the player picks his bubble's from. The same in every plugin.</summary>
public static class CaretakerSwatches
{
    private const float Side = 28, Gap = 10, Ring = 3.5f;

    /// <summary>Gets how large the row is, in pixels.</summary>
    public static Vector2 Size => new Vector2((CaretakerColours.All.Count * (Side + Gap)) - Gap + (2 * Ring), Side + (2 * Ring)) * ImGuiHelpers.GlobalScale;

    /// <summary>
    /// Draws them at the cursor. The ring around the chosen one has the colour of the words around it, so it shows on a light
    /// window too.
    /// </summary>
    /// <param name="chosen">What the player has now.</param>
    /// <returns>What they just picked, for <see cref="CaretakerShare.Paint"/>, or null.</returns>
    public static CaretakerColour? Draw(CaretakerColour chosen)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var ink = ImGui.GetColorU32(ImGuiCol.Text);
        CaretakerColour? picked = null;
        var x = Ring * scale;
        foreach (var colours in CaretakerColours.All)
        {
            var from = start + new Vector2(x, Ring * scale);
            var middle = from + new Vector2(Side / 2 * scale);
            ImGui.SetCursorScreenPos(from);
            if (ImGui.InvisibleButton($"##caretaker-colour-{colours.Colour}", new Vector2(Side * scale)))
            {
                picked = colours.Colour;
            }

            draw.AddCircleFilled(middle, Side / 2 * scale, ImGui.GetColorU32(colours.Surface), 32);
            draw.AddCircle(middle, ((Side / 2) - 1) * scale, ImGui.GetColorU32(colours.Edge), 32, 2 * scale);
            if (colours.Colour == chosen || ImGui.IsItemFocused())
            {
                draw.AddCircle(middle, ((Side / 2) + 2.5f) * scale, ink, 40, (colours.Colour == chosen ? 2.5f : 1) * scale);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                ImGui.SetTooltip(colours.Colour.ToString());
            }

            x += (Side + Gap) * scale;
        }

        // What comes next goes on after the whole row.
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(Size);
        return picked;
    }
}
