using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Renomaly.Caretaker;

/// <summary>
/// Caretaker's personal touches (Renomaly approved the lines and the poses, 2026-12-31): he enjoys a head pat, dozes off late
/// at night, keeps a corner of his own, and remembers what the player told him about themselves.
/// </summary>
public sealed partial class CaretakerStage
{
    // What he says when he's woken, one after the other, and while he's patted. How long it stays after its last word, in seconds.
    private static readonly Speech[] Woken = [.. ((string[])["I wasn't asleep. I was resting my windows.", "Hm? Yes. All four walls present.", "You're up late. I shan't tell the cabbages."]).Select(Speech.Of)];
    private static readonly Speech[] OfPats = [.. ((string[])["I'm meant to be working. Do carry on.", "That's quite enough. One more, and then I really must inspect something."]).Select(Speech.Of)];
    private const float AsideStays = 1.8f;

    private readonly Memory memory;
    private readonly CaretakerPats pats = new();
    private readonly CaretakerRest rest = new();
    private readonly CaretakerPastime pastime = new();
    private readonly CaretakerShake shake = new();
    private int wakings;
    private bool wasAway;

    // Whether the pointer was on him or his bubble in the last picture, and whether it was on him.
    private bool pointedAt;
    private bool onHim;

    // What he says in passing, beside his head, and for how long he has been saying it.
    private Speech? aside;
    private float asideFor;

    private float Mutters => aside is { } words ? words.Mouth(words.Said(asideFor)) : 0;

    // Whether he stands where his corner is.
    private bool InCorner => host.Settings is { Corner: { } corner, At: { } at } && Vector2.Distance(corner, at) < 1;

    // What he does when there's nothing to do.
    private CaretakerAct Resting => rest.Dozes ? CaretakerAct.Doze : pastime.Act is { } act ? act : InCorner && Look.Moving && !meets ? CaretakerAct.Corner : CaretakerAct.Wait;

    // What goes before what he's saying.
    private CaretakerAct? Feeling => !Look.Moving ? null : pats.Going ? CaretakerAct.Pat : rest.Wakes ? CaretakerAct.Wake : null;

    // Follows the pointer over him, and lets him doze off. Called every frame.
    private void Rest(float seconds)
    {
        var (pointed, him) = (pointedAt, onHim);
        (pointedAt, onHim) = (false, false);
        var back = wasAway && !host.Away;
        if (wasAway != host.Away)
        {
            wasAway = !wasAway;
            log.Debug($"Caretaker: the player is {(wasAway ? "away" : "back")}.");
        }

        if (phase != Phase.Here || carried || flight is not null || Unseen)
        {
            rest.Reset();
            pastime.Reset();
            pats.Follow(null, seconds);
            aside = null;
            return;
        }

        if (aside is { } words && (asideFor += seconds) > words.Seconds + AsideStays)
        {
            aside = null;
        }

        // A reminder and a question need him, and so does an answer until it's said. Without moving pictures he stays awake.
        var busy = typing || errand is not null || looking is not null || (reply is not null && !Said) || !Look.Moving;
        if (back)
        {
            // He wakes for that without a start.
            rest.Reset();
        }

        if (rest.Next(busy || pointed, TimeOnly.FromDateTime(DateTime.Now), seconds) && him && !busy)
        {
            Mutter(Woken[wakings++ % Woken.Length]);
        }

        // Late at night he dozes off in place of them.
        pastime.Next(busy || pats.Going || rest.Dozes || question.Length > 0 || settles && since < CaretakerMotion.SettleSeconds, reply is { Looks: true }, seconds);
        if (back && !busy && !pats.Going)
        {
            log.Debug("Caretaker: he waves.");
            pastime.Wave();
        }

        var pointer = him && !ImGui.IsMouseDown(ImGuiMouseButton.Left) ? (ImGui.GetMousePos() - place.Feet) / (CaretakerPlace.Unit * Own) : (Vector2?)null;
        if (pats.Follow(pointer is { } at ? at with { Y = -at.Y } : null, seconds) is { } remark)
        {
            Mutter(OfPats[remark]);
        }
    }

    private void Mutter(Speech words) => (aside, asideFor) = (words, 0);

    // Not over his bubble when that stands beside him, for want of room over his head.
    private void DrawAside(ImDrawListPtr draw)
    {
        if (aside is not { } words || (place.BubbleBeside && BubbleTall > 0))
        {
            return;
        }

        var part = Look.Moving ? Math.Min(asideFor / 0.12f, (words.Seconds + AsideStays - asideFor) / 0.25f) : 1;
        if (part > 0)
        {
            using var fade = ImRaii.PushStyle(ImGuiStyleVar.Alpha, Math.Min(1, part));
            DrawDrop(draw, words.Text);
        }
    }

    // On a new visit he comes out in his corner, wherever he was carried on the last one.
    private void ComeToCorner()
    {
        if (host.Settings.Corner is { } corner && host.Settings.At != corner)
        {
            host.Settings.At = corner;
            host.Settings.Save();
        }
    }

    // Says what he makes of what he was told, and does it.
    private CaretakerReply? Remember(MemoryReply? heard)
    {
        if (heard is null)
        {
            return null;
        }

        host.Interrupt();
        if (heard.Changed)
        {
            host.Settings.Save();
        }

        if (heard.Does == MemoryDoes.GoesToCorner && Look.Moving && Vector2.Distance(place.Feet, host.Settings.At ?? place.Feet) > 1)
        {
            (flight, settles) = ((place.Feet, 0, null), false);
        }

        return new CaretakerReply(heard.Says)
        {
            Looks = false,
            Hears = heard.Does == MemoryDoes.AsksName ? words => Remember(memory.HearsName(words)) : null,
        };
    }
}
