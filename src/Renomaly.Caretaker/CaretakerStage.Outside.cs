using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Renomaly.Caretaker;

/// <content>
/// With Dalamud's multi-monitor windows, the plugin's window becomes one of the system as soon as it reaches out of the
/// game's. It then lies over everything the game shows, and Caretaker was hidden behind it, whatever was clicked (DalamudQA,
/// 2026-12-30). Where it would lie over Caretaker, it stands within that window, which draws both.
/// </content>
public sealed partial class CaretakerStage
{
    // The part of the window it stands within, which one it's drawn in, and which one shows the page: 0 for the game's.
    private (Vector2 At, Vector2 Size)? within;
    private uint drawnIn;
    private uint pageIn;
    private bool returns;

    // Whether the player is moving the window it stands beside, also while they hold it still.
    private WindowDrag drag;

    // The window it stands beside while that's one of the system's, all of it, and the screen that's on.
    private static (uint Id, (Vector2 At, Vector2 Size) Place, (Vector2 At, Vector2 Size) Screen)? Outside(string name)
    {
        if (ImGuiP.FindWindowByName(name) is not { IsNull: false, RootWindowDockTree: { IsNull: false, Viewport.IsNull: false } all } || all.ViewportId == ImGui.GetMainViewport().ID)
        {
            return null;
        }

        var monitor = ImGuiP.GetViewportPlatformMonitor(ImGui.FindViewportByID(all.ViewportId));
        return (all.ViewportId, (all.Pos, all.Size), (monitor.WorkPos, monitor.WorkSize));
    }

    // The screen it was put on.
    private static (Vector2 At, Vector2 Size)? ScreenOf(Vector2 feet)
    {
        ref var monitors = ref ImGui.GetPlatformIO().Monitors;
        for (var i = 0; i < monitors.Size; i++)
        {
            if (Holds(monitors[i].WorkPos, monitors[i].WorkSize, feet))
            {
                return (monitors[i].WorkPos, monitors[i].WorkSize);
            }
        }

        return null;
    }

    private static bool Holds(Vector2 at, Vector2 size, Vector2 feet) => feet.X >= at.X && feet.Y >= at.Y && feet.X <= at.X + size.X && feet.Y <= at.Y + size.Y;

    private CaretakerPlace Stand(Vector2? feet)
    {
        var (beside, taller) = (alone ? null : Beside, art.Taller * CaretakerPlace.Unit);
        var (was, page) = (drawnIn, pageIn);
        (within, drawnIn, pageIn) = (null, 0, 0);
        drag = drag.Next(Beside?.At, ImGui.IsMouseDown(ImGuiMouseButton.Left));
        CaretakerPlace found;
        if (beside is { } window && Outside(SideWindow) is var (id, all, monitor))
        {
            var game = ImGui.GetMainViewport();
            var screen = feet is { } at ? ScreenOf(at) ?? monitor : monitor;
            var stage = feet is { } put && Holds(game.WorkPos, game.WorkSize, put) ? (game.WorkPos, game.WorkSize) : screen;

            // By what can be seen of the window, also while it's clear of that, or it would change size and place by turns. One
            // that's too small to stand in doesn't count.
            var seen = Vector2.Min(all.At + all.Size, monitor.At + monitor.Size) - Vector2.Max(all.At, monitor.At);
            var body = CaretakerPlace.Needs(taller, drawnSize, Scale);
            bubbleSize = Sized(seen.X >= body.X && seen.Y >= body.Y ? seen : stage.Item2);
            var tall = carried ? 0 : BubbleTall;
            (found, within) = CaretakerPlace.FindClear(feet, window, all, stage, screen, Scale, tall, taller, drawnSize, Unseen, drag.Going, bubbleSize);
            (drawnIn, pageIn) = (within is null ? 0 : id, id);
        }
        else
        {
            var around = Around;
            bubbleSize = Unseen || carried ? Sized(around.Size) : CaretakerPlace.BubbleAt(feet, beside, around, Scale, paperTall, taller, drawnSize);
            found = CaretakerPlace.Find(feet, beside, around, Scale, carried ? 0 : BubbleTall, taller, drawnSize, bubbleSize);
        }

        // Nothing shows its size while it's switched off.
        float Sized(Vector2 room) => Unseen ? 1 : CaretakerPlace.BubbleFor(drawnSize, carried ? 0 : paperTall, room, Scale);

        returns = was != 0 && drawnIn == 0;

        // ImGui puts a window in front of all others when it comes back into the game's.
        toFront |= page != pageIn;
        return found;
    }

    // Before each of its two windows.
    private void Choose()
    {
        if (drawnIn != 0 || returns)
        {
            ImGui.SetNextWindowViewport(drawnIn != 0 ? drawnIn : ImGui.GetMainViewport().ID);
        }
    }

    // What's drawn over everything in that window.
    private static ImDrawListPtr Front(uint id) => id != 0 && ImGui.FindViewportByID(id) is { IsNull: false } its ? ImGui.GetForegroundDrawList(its) : ImGui.GetForegroundDrawList();
}
