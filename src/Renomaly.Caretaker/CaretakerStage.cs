using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Renomaly.Caretaker;

/// <summary>
/// Caretaker: hops out of the plugin's window, stands beside it, and says the answer itself
/// (Renomaly, 2026-12-27: "Maybe its better if Caretaker pops out of the EstateKeeper window?"). The player can carry it
/// anywhere, and it stays there. It comes only when it's called, and it never buys, enters, plants or travels by itself.
/// </summary>
public sealed partial class CaretakerStage : ICaretakerFigure
{
    private const ImGuiWindowFlags Loose = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing
        | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;

    private const int LongestQuestion = 160;

    // How long it takes to hop out of the window or back into it, in seconds, and how small it is in there.
    private const float HopSeconds = 0.75f;
    private const float InWindow = 0.12f;

    private readonly ICaretakerHost host;
    private readonly ITextureProvider textures;
    private readonly IPluginLog log;

    // Every plugin draws into the same ImGui, so his windows carry the name of the plugin that shows him.
    private readonly string figureWindow;
    private readonly string bubbleWindow;
    private readonly string[] windows;

    private readonly CaretakerArt art;
    private readonly CaretakerLight light;
    private readonly CaretakerWardrobe wardrobe = new();
    private CaretakerMotion motion = new();

    private Phase phase;
    private float since;

    // Where its face is in the window's header, from the window's corner, and where it stands.
    private Vector2 faceAt;
    private CaretakerPlace place;

    // How tall its bubble is as it comes, at 100% UI scale, and on the screen.
    private float paperTall;

    private float BubbleTall => paperTall * Words;

    // While it's carried: where the pointer holds it, from its feet, and how fast it goes, in its own units a second.
    private Vector2? held;
    private bool carried;
    private float speed;

    // What it's held over and for how long, and where it hops back from once it was dropped there.
    private CaretakerFind? over;
    private float overFor;
    private (Vector2 From, float Time, CaretakerFind? About)? flight;

    // How far the field for questions is there at the end of the bubble, from 0 to 1.
    private float rolled;

    private string question = string.Empty;
    private bool typing;
    private bool focusField;
    private bool toFront;

    // Whether the field has the keyboard.
    private bool inField;

    private enum Phase
    {
        /// <summary>It's in the window: only its face shows, on its button.</summary>
        Home,

        /// <summary>It hops out.</summary>
        Out,

        /// <summary>It stands there.</summary>
        Here,

        /// <summary>It hops back.</summary>
        Back,
    }

    /// <summary>Initializes a new instance of the <see cref="CaretakerStage"/> class.</summary>
    /// <param name="host">The plugin that shows it.</param>
    /// <param name="textures">Dalamud's textures.</param>
    /// <param name="log">Where it notes what went wrong.</param>
    public CaretakerStage(ICaretakerHost host, ITextureProvider textures, IPluginLog log)
    {
        ArgumentNullException.ThrowIfNull(host);
        (this.host, this.textures, this.log) = (host, textures, log);
        figureWindow = $"##{host.Name.ToLowerInvariant()}-caretaker";
        bubbleWindow = figureWindow + "-bubble";
        windows = [bubbleWindow, figureWindow];
        art = new CaretakerArt(textures, log);
        light = new CaretakerLight(host.Look);
        memory = new Memory(host.Settings, host.CropCalled);
    }

    /// <summary>Gets a value indicating whether it's out of the window, or on its way.</summary>
    public bool IsOut => phase != Phase.Home;

    /// <summary>Gets the light of its lantern on the page.</summary>
    public CaretakerLight Light => light;

    ICaretakerLantern ICaretakerFigure.Lantern => light;

    /// <summary>Gets where its lantern's flame is on the screen.</summary>
    public Vector2 Flame => place.Feet + art.Flame;

    private ICaretakerLook Look => host.Look;

    // What the player picked for his bubble.
    private CaretakerColours Paint => CaretakerColours.In(host.Settings.Colour);

    private static float Scale => ImGuiHelpers.GlobalScale;

    /// <summary>Has it wear what fits the event that runs in the game, or its own scarf (Renomaly, 2026-12-27: "Build them as drawn").</summary>
    public void Dress()
    {
        var season = wardrobe.At(DateTimeOffset.UtcNow, EventRuns());
#if QA_BUILD
        season = QaWears ?? season;
#endif
        Wears = host.Settings.Outfits ? season : CaretakerSeason.None;
        art.Wear(Wears);
    }

    /// <summary>Gets what it wears now.</summary>
    public CaretakerSeason Wears { get; private set; }

    /// <summary>Gets or sets what says whether one of the game's events runs. A test without the game has its own.</summary>
    public Func<bool> EventRuns { get; set; } = GameHasEvent;

#if QA_BUILD
    /// <summary>Gets or sets what a test has it wear, at any time of the year.</summary>
    public CaretakerSeason? QaWears { get; set; }

#endif
    // The player has switched it off: only the bubble with the field comes, without the figure.
    private bool Unseen => !host.Settings.Shown;

    /// <summary>Calls it out of the window, or sends it back.</summary>
    /// <param name="face">Where its face is on the screen.</param>
    public void Toggle(Vector2 face)
    {
        faceAt = face - host.Window.At;
        if (phase is Phase.Home or Phase.Back)
        {
            Come();
        }
        else
        {
            Leave();
        }
    }

    /// <summary>Calls it out of the window.</summary>
    public void Come()
    {
        if (phase is Phase.Out or Phase.Here)
        {
            return;
        }

        phase = Phase.Out;
        (since, rolled, flight, settles) = (0, 0, null, false);
        (errand, visiting, alone, meets) = (null, false, false, false);
        ComeToCorner();
        motion = new CaretakerMotion();
        question = string.Empty;
        focusField = true;
        toFront = true;
        light.Clear();
        reply = null;
        asked = string.Empty;
        Dress();
        if (!Look.Moving || Unseen)
        {
            Arrive();
        }
    }

    /// <summary>Sends it back into the window.</summary>
    public void Leave()
    {
        if (phase is Phase.Home or Phase.Back)
        {
            return;
        }

        light.Clear();
        light.Seek(false);
        (since, held, carried, flight, over) = (0, null, false, null, null);
        errand = null;
        phase = Look.Moving && !Unseen && (alone || Beside is not null) ? Phase.Back : Phase.Home;
        host.Forget();
    }

    /// <summary>Hops out of a window while it's still out beside another one.</summary>
    /// <param name="face">Where its face is on the screen, in the window it goes to.</param>
    public void ComeOver(Vector2 face)
    {
        Vanish();
        Toggle(face);
    }

    /// <summary>It's gone at once, without a hop.</summary>
    public void Vanish()
    {
        light.Clear();
        light.Seek(false);
        (phase, since, held, carried, flight, over) = (Phase.Home, 0, null, false, null, null);
        (errand, visiting, alone, meets, reply, looking) = (null, false, false, false, null, null);
        (typing, inField) = (false, false);
        host.Forget();
    }

    /// <summary>Greets the player anew, because the plugin that gave its last answer is gone.</summary>
    public void StartOver()
    {
        light.Clear();
        (errand, reply, looking, asked) = (null, null, null, string.Empty);
        if (phase == Phase.Here)
        {
            Greet();
        }
    }

    /// <summary>Tells where its face is in the window's header, which can change while it's out.</summary>
    /// <param name="face">The face's middle on the screen.</param>
    public void FaceIs(Vector2 face) => faceAt = face - host.Window.At;

    /// <summary>Draws it and its bubble. Called every frame, after the windows.</summary>
    public void Draw()
    {
        art.Tidy();
        Notice(ImGui.GetIO().DeltaTime);
        if (phase == Phase.Home)
        {
            return;
        }

        Carry();
        Stay(ImGui.GetIO().DeltaTime);

        // The window went away under it. Where the player put it, it stays.
        var put = Unseen ? null : meets ? shownTo : host.Settings.At;
        if (Beside is null && ((put is null && !alone) || visiting && !alone))
        {
            phase = Phase.Home;
            light.Clear();
            light.Seek(false);
            return;
        }

        var seconds = ImGui.GetIO().DeltaTime;
        since += seconds;
        Grow(seconds);
        using var style = PushStyle();
        using var face = Look.Push(CaretakerFace.Body);
        var where = Stand(carried ? held is { } hold ? ImGui.GetMousePos() - hold : place.Feet : put);
        place = where;
        Attend();
        Hop(seconds);
        if (phase == Phase.Home)
        {
            return;
        }

        Fly(seconds);
        Rest(seconds);
        if (phase == Phase.Here && !carried && flight is null)
        {
            Speak(seconds);
        }

        Roll(seconds);
        BringToFront();
        DrawBubble();
        if (!Unseen)
        {
            DrawFigure();
            light.DrawSparks(Front(pageIn), place.Feet + art.Flame);
            DrawJoy();
        }
    }

    /// <inheritdoc/>
    public void Rest() => art.Tidy();

    public void Dispose() => art.Dispose();

    // Every event of the game's year has a number there while it runs.
    private static unsafe bool GameHasEvent()
    {
        var game = GameMain.Instance();
        if (game is null)
        {
            return false;
        }

        foreach (var one in game->ActiveFestivals)
        {
            if (one.Id != 0)
            {
                return true;
            }
        }

        return false;
    }

    private void Arrive()
    {
        phase = Phase.Here;
        since = 0;
        if (errand is not null)
        {
            Deliver();
        }
        else if (!Cheer())
        {
            Greet(called: true);
        }
    }

    private void Hop(float seconds)
    {
        if (phase is Phase.Out or Phase.Back && since >= HopSeconds)
        {
            if (phase == Phase.Out)
            {
                Arrive();
            }
            else
            {
                phase = Phase.Home;
            }
        }

        if (Look.Moving)
        {
            motion.Move(Cue(), seconds);
        }
        else
        {
            motion.Settle(Cue());
        }
    }

    private CaretakerCue Cue()
    {
        if (phase is Phase.Out or Phase.Back)
        {
            var part = phase == Phase.Out ? since / HopSeconds : 1 - (since / HopSeconds);
            return new CaretakerCue(part < 0.72f ? CaretakerAct.Jump : CaretakerAct.Fall);
        }

        if (carried)
        {
            return new CaretakerCue(CaretakerAct.Carried) { Speed = speed, Say = Protests };
        }

        if (flight is { } hop)
        {
            return new CaretakerCue(hop.Time < FlightSeconds * 0.7f ? CaretakerAct.Jump : CaretakerAct.Fall);
        }

        if (Look.Moving && settles && shake.Dizzy && !typing && since < CaretakerSkits.Seconds(CaretakerAct.Dizzy))
        {
            return new CaretakerCue(CaretakerAct.Dizzy) { Say = Mouth };
        }

        if (Look.Moving && settles && since < CaretakerMotion.SettleSeconds && !typing)
        {
            return new CaretakerCue(CaretakerAct.Settle);
        }

        if (since < CaretakerMotion.LandSeconds && Look.Moving && !settles)
        {
            return new CaretakerCue(CaretakerAct.Land);
        }

        var act = typing ? CaretakerAct.Listen : looking is null && Feeling is { } feels ? feels : Act();
        return new CaretakerCue(act) { Job = act == CaretakerAct.Job && reply is { } now ? now.Job : 0, Pointer = Look.Moving ? Pointer() : null, Say = !Look.Moving ? 0 : Mouth > 0 ? Mouth : Mutters, PageOnRight = place.PageOnRight };
    }

    // Where the pointer is from its face. Its eyes look as far as they can when it's about a hand's width away.
    private Vector2? Pointer()
    {
        var mouse = ImGui.GetMousePos();
        return ImGui.IsMousePosValid(ref mouse) ? (mouse - place.Feet + new Vector2(0, 112 * Own)) / (new Vector2(260, 200) * Scale) : null;
    }

    // In front of the plugin's window whenever that one is in use, as it can stand over it. Every click brings the window
    // to the front, also when it was in use before (DalamudQA, 2026-12-30).
    private void BringToFront()
    {
        if (toFront || (host.Window.IsFocused && Under(host.Window.Name)) || (meets && host.SetUp is { IsFocused: true } setUp && Under(setUp.Name)))
        {
            foreach (var name in windows)
            {
                if (ImGuiP.FindWindowByName(name) is { IsNull: false } mine)
                {
                    ImGuiP.BringWindowToDisplayFront(mine);
                }
            }
        }

        toFront = false;
    }

    // Whether its bubble or the figure is behind that window.
    private bool Under(string window)
    {
        if (ImGuiP.FindWindowByName(window) is not { IsNull: false } other)
        {
            return false;
        }

        var at = ImGuiP.FindWindowDisplayIndex(other.RootWindowDockTree);
        foreach (var name in windows)
        {
            if (ImGuiP.FindWindowByName(name) is { IsNull: false } mine && ImGuiP.FindWindowDisplayIndex(mine) < at)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Draws the field for questions, at the end of its bubble (chosen by Renomaly, 2026-12-29).</summary>
    private void DrawQuestion(ImDrawListPtr draw, Vector2 from, Vector2 size, bool ready)
    {
        var round = size.Y / 2;
        draw.AddRectFilled(from, from + size, ImGui.GetColorU32(Paint.Surface2), round);
        var (entered, active) = (false, false);
        if (ready)
        {
            var hint = reply?.Hint ?? (asked.Length == 0 ? "Ask a question" : "Ask another question");
            using var letters = CaretakerPen.Letters(Look, CaretakerFace.Body, bubbleSize);
            ImGui.SetWindowFontScale(letters.Zoom);
            var line = ImGui.GetTextLineHeight();
            using (ImRaii.PushColor(ImGuiCol.FrameBg, Vector4.Zero).Push(ImGuiCol.FrameBgHovered, Vector4.Zero).Push(ImGuiCol.FrameBgActive, Vector4.Zero)
                .Push(ImGuiCol.Text, Paint.Text).Push(ImGuiCol.TextDisabled, Paint.Muted))
            using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(15 * Words, (size.Y - line) / 2)))
            {
                ImGui.SetCursorScreenPos(from);
                ImGui.SetNextItemWidth(size.X - (40 * Words));
                if (focusField)
                {
                    ImGui.SetKeyboardFocusHere();
                    focusField = false;
                }

                entered = ImGui.InputTextWithHint("##question", hint, ref question, LongestQuestion, ImGuiInputTextFlags.EnterReturnsTrue);
                active = inField = ImGui.IsItemActive();
                typing = active && question.Length > 0;
            }

            ImGui.SetWindowFontScale(1);
        }

        draw.AddRect(from, from + size, ImGui.GetColorU32(active ? Paint.Accent : Paint.Border), round, ImDrawFlags.None, 1.5f * Words);

        // The arrow at its end asks, as Enter does.
        var full = question.Trim().Length > 0;
        var middle = new Vector2(from.X + size.X - round, from.Y + round);
        var reach = 14 * Words;
        ImGui.SetCursorScreenPos(middle - new Vector2(reach));
        var pressed = ImGui.InvisibleButton("##send", new Vector2(2 * reach));
        var hovered = ImGui.IsItemHovered();
#if TEST_COMMANDS
        host.Tests?.Text("caretaker.question", ref question, ref entered, LongestQuestion);
        host.Tests?.Press("caretaker.send", ref pressed);
        full = question.Trim().Length > 0;
#endif
        draw.AddCircleFilled(middle, reach, ImGui.GetColorU32(!full ? Paint.Surface3 : hovered ? Paint.AccentHover : Paint.Accent), 32);
        DrawIcon(FontAwesomeIcon.ArrowRight, middle, 13 * Words, ImGui.GetColorU32(full ? Paint.OnAccent : Paint.Muted));
        if ((entered || pressed) && full)
        {
            Ask(question.Trim());
            question = string.Empty;
        }
    }

    private void DrawFigure()
    {
        var unit = CaretakerPlace.Unit * Own;
        var feet = place.Feet;
        var size = 1f;
        if (flight is { } hop)
        {
            var way = Math.Clamp(hop.Time / FlightSeconds, 0, 1);
            feet = Vector2.Lerp(hop.From, place.Feet, way * way * (3 - (2 * way))) - new Vector2(0, MathF.Sin(way * MathF.PI) * 60 * Scale);
        }

        if (phase is Phase.Out or Phase.Back)
        {
            // It grows on its way out of the button and gets small on its way in.
            var u = Math.Clamp(phase == Phase.Out ? since / HopSeconds : 1 - (since / HopSeconds), 0, 1);
            var way = 1 - MathF.Pow(1 - u, 1.7f);
            size = InWindow + ((1 - InWindow) * MathF.Pow(way, 1.2f));

            // Without the window it hops up from where it's going to stand.
            var starts = Beside is not var (corner, _) ? place.Feet : corner + (meets ? cameFrom : faceAt) + new Vector2(0, 10 * Scale);
            feet = Vector2.Lerp(starts, place.Feet, way) - new Vector2(0, MathF.Sin(u * MathF.PI) * 70 * Scale);
        }

        var (from, to) = place.Body(Scale);
        ImGui.SetNextWindowPos(from, ImGuiCond.Always);
        ImGui.SetNextWindowSize(to - from, ImGuiCond.Always);
        Choose();
        using var style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero).Push(ImGuiStyleVar.WindowBorderSize, 0f).Push(ImGuiStyleVar.WindowMinSize, Vector2.One);
        var stands = phase == Phase.Here && !carried && flight is null;
        var open = ImGui.Begin(figureWindow, Loose | ImGuiWindowFlags.NoBackground | (stands ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs));
        using var ends = default(Ending);
        if (open)
        {
            if (stands)
            {
                Touch(to - from);
            }

            var draw = ImGui.GetWindowDrawList();
            draw.PushClipRectFullScreen();
            if (stands)
            {
                DrawFootShadow(draw, feet + new Vector2(motion.Pose.Aside * unit, 0));
            }

            art.Draw(draw, motion, feet, unit * size);
            if (carried && over is { } about && overFor >= Settles)
            {
                DrawAsk(draw, about);
            }
            else if (carried && !meets && host.Settings.At is not null && HeldHome)
            {
                DrawDrop(draw, "Drop me here, and I'll stay with the window");
            }
            else if (carried)
            {
                DrawLifted(draw);
            }
            else if (stands)
            {
                DrawAside(draw);
            }

            draw.PopClipRect();
        }
    }

    private void DrawFootShadow(ImDrawListPtr draw, Vector2 feet)
    {
        var up = Math.Clamp(1 - (motion.Pose.Up / 1.5f), 0.3f, 1);
        for (var i = 0; i < 6; i++)
        {
            var reach = new Vector2((52 - (i * 7)) * up, 6.5f - (i * 0.8f)) * Own;
            for (var j = 0; j < 32; j++)
            {
                var (sin, cos) = MathF.SinCos(j * MathF.Tau / 32);
                draw.PathLineTo(feet + new Vector2(0, -2 * Own) + (new Vector2(cos, sin) * reach));
            }

            draw.PathFillConvex(ImGui.GetColorU32(new Vector4(0, 0, 0, 0.09f)));
        }
    }

    // Softer the further from the edge, as if it stood a little over what's behind.
    private void DrawShadow(ImDrawListPtr draw, Vector2 from, Vector2 to, float round, float strength)
    {
        draw.PushClipRectFullScreen();
        for (var i = 1; i <= 7; i++)
        {
            var more = new Vector2(i * 2.2f * Words);
            var down = new Vector2(0, 5 * Words);
            draw.AddRectFilled(from - more + down, to + more + down, ImGui.GetColorU32(new Vector4(0, 0, 0, 0.045f * strength)), round + more.X);
        }

        draw.PopClipRect();
    }

    private void PutDown(Vector2? at)
    {
        (since, settles) = (0, true);
        host.Settings.At = at;
        host.Settings.Save();
        if (meets)
        {
            Settled(at);
        }
    }

    /// <summary>Goes a little too far and comes back.</summary>
    private static float Springy(float part)
    {
        part = Math.Clamp(part, 0, 1);
        const float Back = 1.9f;
        return 1 + ((Back + 1) * MathF.Pow(part - 1, 3)) + (Back * MathF.Pow(part - 1, 2));
    }
}
