using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Renomaly.Caretaker;

/// <summary>Another plugin's window. All plugins draw into the same ImGui, so its name is enough to find it.</summary>
/// <param name="name">Its name, as ImGui knows it.</param>
internal sealed class GuestWindow(string name) : ICaretakerWindow
{
    public string Name => name;

    public Vector2 At => Its is { IsNull: false } window ? window.Pos : default;

    // It may be drawn after him in a frame, and then it was there in the last one.
    public (Vector2 At, Vector2 Size)? Place => Its is { IsNull: false } window && (window.Active || window.WasActive) && !window.Hidden ? (window.Pos, window.Size) : null;

    public (Vector2 At, Vector2 Size)? Screen
    {
        get
        {
            var main = ImGui.GetMainViewport();
            return Its is { IsNull: false } window && window.ViewportId == main.ID ? (main.WorkPos, main.WorkSize) : null;
        }
    }

    public bool IsFocused
    {
        get
        {
            var used = ImGui.GetCurrentContext().NavWindow;
            return !used.IsNull && Its is { IsNull: false } window && used.RootWindow == window.RootWindow;
        }
    }

    private ImGuiWindowPtr Its => ImGuiP.FindWindowByName(name);
}
