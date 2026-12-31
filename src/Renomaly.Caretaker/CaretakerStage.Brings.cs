using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Renomaly.Caretaker;

/// <summary>
/// Caretaker with a reminder: when the player has switched that on, it comes out by itself, says what's due in place of the
/// pop-up, and goes back once that's said (Renomaly, 2026-12-27: "I love those ideas. Do all of them.").
/// </summary>
public sealed partial class CaretakerStage
{
    // What it came to say, until the player asks something else.
    private CaretakerReply? errand;

    // It came by itself, so there's no field for questions until it's clicked.
    private bool visiting;

    // It came out while the window was closed, so it stands in the screen's corner and stays there when that opens.
    private bool alone;

    /// <summary>Gets a value indicating whether it can come with a reminder: not while it's out already, in a duty or in a fight.</summary>
    public bool MayCome => phase == Phase.Home && host.Settings is { Shown: true, Brings: true } && !host.Busy;

    /// <summary>Gets a value indicating whether what it came to say is still what it says.</summary>
    public bool Brings => errand is not null && phase is Phase.Out or Phase.Here && (phase == Phase.Out || ReferenceEquals(reply, errand));

    /// <summary>Gets a value indicating whether it has said all of it, and the player doesn't point at it: then its time runs.</summary>
    public bool Heard => phase == Phase.Here && Said && !attended && !carried;

    /// <summary>
    /// Gets what it covers of the screen, or null while it's away. The pop-ups stay clear of that, also when the player called
    /// it (DalamudQA, 2026-12-31: a reminder came up under Caretaker, partly hidden).
    /// </summary>
    public (Vector2 From, Vector2 To)? Covers
    {
        get
        {
            if (!Brings && phase != Phase.Here)
            {
                return null;
            }

            var (corner, side) = Unseen ? place.Alone(Scale) : place.Bubble(Scale);
            var size = new Vector2(CaretakerPlace.BubbleWide * Scale, bubbleTall);
            var paper = (From: corner - (size * side), To: corner + (size * (Vector2.One - side)));
            if (Unseen)
            {
                return bubbleTall > 0 ? paper : null;
            }

            var (from, to) = place.Body(Scale);
            return bubbleTall > 0 ? (Vector2.Min(from, paper.From), Vector2.Max(to, paper.To)) : (from, to);
        }
    }

    /// <summary>Comes out to say something, or says it after what it came with.</summary>
    /// <param name="says">What it says.</param>
    /// <param name="about">What it's about, in small words over it.</param>
    public void Bring(CaretakerReply says, string about)
    {
        var came = !IsOut;
        if (came)
        {
            Come();
            (visiting, focusField, alone) = (true, false, host.Window.Place is null);
        }

        errand = says;
        errandAbout = about;
        if (phase == Phase.Here)
        {
            Deliver();
        }
    }

    /// <summary>Has the reminder read how things are by now, without saying it all again.</summary>
    /// <param name="says">What it says now.</param>
    public void Reword(CaretakerReply says)
    {
        if (phase == Phase.Here && Brings)
        {
            reply = says;
        }

        errand = says;
    }

    /// <summary>The reminder is over. It goes back, unless the player has asked it something.</summary>
    public void BroughtIt()
    {
        var said = Brings;
        errand = null;
        if (visiting && said)
        {
            Leave();
        }
        else if (said)
        {
            Say(host.Greeting());
        }
    }

    private string errandAbout = string.Empty;
    private bool attended;

    private void Deliver()
    {
        light.Clear();
        asked = errandAbout;
        Say(errand!);
    }

    // Whether the pointer is on it or on its bubble.
    private void Attend()
    {
        var mouse = ImGui.GetMousePos();
        attended = (Brings || (meets && phase == Phase.Here)) && Covers is var (from, to) && mouse.X >= from.X && mouse.Y >= from.Y && mouse.X <= to.X && mouse.Y <= to.Y;
    }
}
