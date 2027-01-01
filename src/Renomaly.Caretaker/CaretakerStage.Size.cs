using Dalamud.Bindings.ImGui;

namespace Renomaly.Caretaker;

/// <summary>
/// How large Caretaker is: the mouse wheel over it changes that, and so does asking it, or Settings (Renomaly, 2026-12-29: "is
/// it possible to make it so he can be resized by the user?"). Its bubble and what it says in passing go with it.
/// </summary>
public sealed partial class CaretakerStage
{
    // How large it's drawn, on its way to what the player wants, and how long ago the wheel was last turned.
    private float drawnSize = 1;
    private float? turned;

    // How large its bubble is with that, 1 for as it comes.
    private float bubbleSize = 1;

    // Of everything that belongs to the figure.
    private float Own => Scale * drawnSize;

    // Of everything in its bubble.
    private float Words => Scale * bubbleSize;

    /// <summary>Makes it larger or smaller.</summary>
    /// <param name="percent">How large, 100 for as it comes. As far as it goes at most.</param>
    /// <returns>Whether that changed anything.</returns>
    public bool Resize(int percent)
    {
        var (before, now) = (host.Settings.Size, Math.Clamp(percent, CaretakerPlace.Smallest, CaretakerPlace.Largest));
        host.Settings.Size = now;
        return now != before;
    }

    private void Wheel()
    {
        var turns = ImGui.GetIO().MouseWheel;
        if (turns != 0 && Resize(host.Settings.Size + (Math.Sign(turns) * CaretakerPlace.Notch)))
        {
            turned = 0;
        }
    }

    // It grows softly, and what the wheel was turned to is kept once it rests.
    private void Grow(float seconds)
    {
        var wants = Math.Clamp(host.Settings.Size, CaretakerPlace.Smallest, CaretakerPlace.Largest) / 100f;
        drawnSize = Look.Moving && phase == Phase.Here && Math.Abs(wants - drawnSize) > 0.002f ? drawnSize + ((wants - drawnSize) * Math.Min(1, seconds * 12)) : wants;
        if (turned is { } ago && (turned = ago + seconds) > 0.8f)
        {
            turned = null;
            host.Settings.Save();
        }
    }
}
