using System.Numerics;
using System.Text.Json.Nodes;
using Dalamud.Plugin.Services;

namespace Renomaly.Caretaker;

/// <summary>
/// The one Caretaker of all of Renomaly's plugins, as one plugin uses him. Every plugin carries him, and the newest one shows
/// him ("One Caretaker for all plugins", 2026-12-29). What a plugin asks of him goes to the one that shows him, and that one
/// passes a question to whichever plugin can answer it. Alone, a plugin has him to itself, as before there were others.
/// </summary>
public sealed partial class CaretakerShare : IDisposable
{
    private readonly ICaretakerHost host;
    private readonly ICaretakerWire? wire;
    private readonly Action<Exception, string> log;
    private readonly ICaretakerFigure figure;
    private readonly CaretakerStage? stage;
    private readonly CaretakerCircle circle;
    private readonly ReplyBook book = new();
    private readonly string me;
    private readonly Func<CaretakerCard, CaretakerCard> poses;

    // Which plugin shows him, or null while none can. The others are reached from the first look on.
    private string? shower;
    private bool ready;
    private bool broken;

    // What the others last heard of this plugin.
    private CaretakerCard? said;

    // What the player chose, as this plugin last knew it.
    private CaretakerChoices choices;

    /// <summary>Initializes a new instance of the <see cref="CaretakerShare"/> class.</summary>
    /// <param name="host">The plugin.</param>
    /// <param name="textures">Dalamud's textures.</param>
    /// <param name="log">Where it notes what went wrong.</param>
    /// <param name="wire">What the plugins reach each other through, or null for one that keeps him to itself.</param>
    /// <param name="poses">Has it say something else about itself, such as another version. Only for the pretend plugin.</param>
    public CaretakerShare(ICaretakerHost host, ITextureProvider textures, IPluginLog log, ICaretakerWire? wire, Func<CaretakerCard, CaretakerCard>? poses = null)
        : this(host, h => new CaretakerStage(h, textures, log), wire, (error, words) => log.Error(error, words), poses)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CaretakerShare"/> class with a figure of its own, for tests.</summary>
    /// <param name="host">The plugin.</param>
    /// <param name="makes">Makes the figure for the host that it gets.</param>
    /// <param name="wire">What the plugins reach each other through, or null.</param>
    /// <param name="log">Where it notes what went wrong.</param>
    /// <param name="poses">Has it say something else about itself, or null.</param>
    public CaretakerShare(ICaretakerHost host, Func<ICaretakerHost, ICaretakerFigure> makes, ICaretakerWire? wire, Action<Exception, string> log, Func<CaretakerCard, CaretakerCard>? poses = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(makes);
        ArgumentNullException.ThrowIfNull(log);
        (this.host, this.wire, this.log, this.poses) = (host, wire, log, poses ?? (c => c));
        me = wire?.Me ?? host.Name;
        beside = me;
        choices = Chosen();
        if (choices is { ChangedAt: 0, IsChosen: true })
        {
            // From before there was a time to note. It counts more than what nobody has ever touched.
            choices = choices with { ChangedAt = 1 };
            host.Settings.ChangedAt = 1;
        }

        circle = new CaretakerCircle(this.poses(new CaretakerCard(me, host.Name)));
        figure = makes(new Shared(this));
        stage = figure as CaretakerStage;
        figure.Lantern.Elsewhere = FindElsewhere;
        if (wire is null)
        {
            ready = true;
            Settle();
        }
        else
        {
            wire.Ticks = Tick;
            wire.Hears = Hear;
            wire.Answers = Answer;
        }
    }

    /// <summary>Gets whether the player can call him from this plugin, and if not, what they can do about it.</summary>
    public CaretakerStanding Standing => ready ? circle.Standing : CaretakerStanding.Ready;

    /// <summary>Gets a value indicating whether this plugin shows him.</summary>
    public bool Shows => ready && shower == me;

    /// <summary>Gets a value indicating whether he's out beside this plugin's window, or on his way.</summary>
    public bool IsOut => Shows ? figure.IsOut && beside == me : State.IsOut;

    /// <summary>Gets the light of his lantern on this plugin's page.</summary>
    public CaretakerLight Light => stage?.Light ?? throw new InvalidOperationException("Only the real figure has a light.");

    /// <summary>Gets what he says now, for DalamudQA and tests.</summary>
    public CaretakerReply? Reply => figure.Reply;

    /// <summary>
    /// Whether he's out and still says this, whichever plugin shows him. For an answer of this plugin's that's over by itself,
    /// such as one about a trip.
    /// </summary>
    /// <param name="reply">The answer, as this plugin gave it.</param>
    public bool Says(CaretakerReply reply) => reply is not null && ReferenceEquals(Shows ? figure.IsOut ? figure.Reply : null : book.Of(State.Says), reply);

    /// <summary>Gets what he wears now.</summary>
    public CaretakerSeason Wears => Shows ? figure.Wears : State.Wears;

    /// <summary>Gets a value indicating whether he can come with a reminder of this plugin's.</summary>
    public bool MayCome => Shows ? figure.MayCome : State.MayCome && !host.Busy;

    /// <summary>Gets a value indicating whether the reminder he came with from this plugin is still what he says.</summary>
    public bool Brings => Shows ? figure.Brings && bringer == me : State.Brings;

    /// <summary>Gets a value indicating whether he has said all of it, and the player doesn't point at him: then its time runs.</summary>
    public bool Heard => Shows ? figure.Heard : State.Heard;

    /// <summary>Gets what he covers of the screen, or null while he's away. A plugin's pop-ups stay clear of that.</summary>
    public (Vector2 From, Vector2 To)? Covers => Shows ? figure.Covers : State.Covers;

    /// <summary>Gets a value indicating whether he tells the player a result himself as soon as it's known, so there's no need for a pop-up.</summary>
    public bool TellsResults => Shows ? figure.TellsResults : State.TellsResults;

#if QA_BUILD
    /// <summary>Gets or sets what a test has him wear, at any time of the year.</summary>
    public CaretakerSeason? QaWears { get => stage?.QaWears; set => (stage ?? throw new InvalidOperationException("Only the real figure can.")).QaWears = value; }

#endif
    /// <summary>Calls him to this plugin's window, or sends him back when he's there.</summary>
    /// <param name="face">Where his face is on the screen.</param>
    public void Toggle(Vector2 face)
    {
        if (broken && ready && shower is null)
        {
            // Nobody else has him, so another try is all there is.
            broken = false;
            Settle();
        }

        Order(() => Toggle(me, face), "toggle", ("at", Parcel.Of(face)));
    }

    /// <summary>Tells where his face is in the window's header. Called while that's drawn.</summary>
    /// <param name="face">The face's middle on the screen.</param>
    public void FaceIs(Vector2 face)
    {
        if (Shows)
        {
            if (beside == me)
            {
                figure.FaceIs(face);
            }
        }
        else if (State.IsOut && face != toldFace)
        {
            toldFace = face;
            Send("face", ("at", Parcel.Of(face)));
        }
    }

    /// <summary>Sends him back into the window.</summary>
    public void Leave() => Order(figure.Leave, "leave");

    /// <summary>Asks him something of this plugin's, as a button does.</summary>
    /// <param name="words">The question.</param>
    public void Ask(string words) => Order(() => Ask(me, words), "ask", ("words", words));

    /// <summary>Has him say something, such as the next step of a tour.</summary>
    /// <param name="next">What he says.</param>
    /// <param name="about">What's over it in small words, or nothing.</param>
    public void Tell(CaretakerReply next, string about = "") => Order(() => Tell(me, next, about), "tell", () => [("reply", book.Write(next)), ("about", about)]);

    /// <summary>He comes out of this plugin's set-up window and says who he is, unless another plugin's player has heard that.</summary>
    /// <param name="from">Where he comes out of the window, on the screen.</param>
    public void Meet(Vector2 from)
    {
        if (!(choices.Met && circle.Others.Any()))
        {
            Order(() => Meet(me, from), "meet", ("at", Parcel.Of(from)));
        }
    }

    /// <summary>He comes out to say something, or says it after what he came with.</summary>
    /// <param name="says">What he says.</param>
    /// <param name="about">What it's about, in small words over it.</param>
    public void Bring(CaretakerReply says, string about) => Order(() => Bring(me, says, about), "bring", () => [("reply", book.Write(says)), ("about", about)]);

    /// <summary>Has the reminder read how things are by now, without saying it all again.</summary>
    /// <param name="says">What it says now.</param>
    public void Reword(CaretakerReply says) => Order(() => Reword(me, says), "reword", () => [("reply", book.Write(says))]);

    /// <summary>The reminder is over. He goes back, unless the player has asked him something.</summary>
    public void BroughtIt() => Order(() => BroughtIt(me), "brought");

    /// <summary>Has him wear what fits the time of the year, once the player has changed that in this plugin.</summary>
    public void Dress()
    {
        Notice();
        if (Shows)
        {
            figure.Dress();
        }

        Say();
    }

    /// <summary>Makes him larger or smaller, for every plugin.</summary>
    /// <param name="percent">How large, 100 for as he comes. As far as it goes at most.</param>
    /// <returns>Whether that changed anything.</returns>
    public bool Resize(int percent)
    {
        var (before, now) = (host.Settings.Size, Math.Clamp(percent, CaretakerPlace.Smallest, CaretakerPlace.Largest));
        host.Settings.Size = now;
        if (now != before)
        {
            Notice();
            Say();
        }

        return now != before;
    }

    /// <summary>Gives his bubble another colour, for every plugin.</summary>
    /// <param name="colour">What the player picked.</param>
    public void Paint(CaretakerColour colour)
    {
        if (host.Settings.Colour != colour)
        {
            host.Settings.Colour = colour;
            Notice();
            Say();
        }
    }

    /// <summary>Draws him, if this is the plugin that does. Called every frame, after the windows.</summary>
    public void Draw()
    {
        if (!Shows)
        {
            figure.Rest();
            figure.Lantern.DrawSparksOver(farFlame);
            return;
        }

        try
        {
            figure.Draw();
        }
        catch (Exception ex)
        {
            // It would take every window of the plugin with it. So this plugin steps back, and another one shows him.
            log(ex, "Caretaker couldn't be drawn, so he's gone from here until this plugin is loaded again.");
            broken = true;
            try
            {
                figure.Vanish();
            }
            catch (Exception again)
            {
                log(again, "Caretaker couldn't be put away.");
            }

            Settle();
        }

        Shine();
        SayChanges();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The others hear it last, and put their lights out themselves.
        try
        {
            if (ready)
            {
                wire?.Say(CaretakerCard.Goodbye(me));
            }
        }
        catch (Exception ex)
        {
            log(ex, "Caretaker couldn't say goodbye to the other plugins.");
        }

        ready = false;
        wire?.Dispose();
        figure.Dispose();
        book.Clear();
    }

    // Once a second.
    private void Tick()
    {
        try
        {
            if (!ready)
            {
                ready = true;
            }
            else
            {
                foreach (var gone in circle.Tick())
                {
                    Gone(gone);
                }
            }

            if (!Shows)
            {
                host.LookForNews();
            }

            Notice();
            circle.Older = wire!.OlderRuns(circle.Heard);
            Settle();
            Say();
        }
        catch (Exception ex)
        {
            log(ex, "Caretaker couldn't look for the other plugins.");
        }
    }

    // Never throws, as it's called by the plugin that speaks.
    private void Hear(string text)
    {
        try
        {
            if (CaretakerCard.Read(text, out var gone) is not { } card || card.Id == me)
            {
                return;
            }

            if (gone)
            {
                if (circle.Leave(card.Id))
                {
                    Gone(card.Id);
                }

                Settle();
                return;
            }

            var isNew = circle.Hear(card);
            if (CaretakerCircle.Fits(circle.Mine, card))
            {
                Notice();
                Take(CaretakerChoices.Newest(choices, card.Choices));
            }

            Settle();
            if (isNew)
            {
                Say();
            }
        }
        catch (Exception ex)
        {
            log(ex, "Caretaker couldn't take in what another plugin said.");
        }
    }

    // Works out who shows him.
    private void Settle()
    {
        circle.Mine = Card();
        var now = circle.Shows?.Id;
        if (now == shower)
        {
            return;
        }

        var had = shower == me;
        shower = now;
        state = default;
        if (had && figure.IsOut)
        {
            figure.Vanish();
        }

        // What the one before had lit goes out with him.
        figure.Lantern.Clear();
        figure.Lantern.Seek(false);
        if (now == me)
        {
            (beside, bringer, last) = (me, null, null);
            told.Clear();
        }

        circle.Mine = Card();
    }

    private CaretakerCard Card() => poses(new(me, host.Name)
    {
        Able = !broken,
        Holds = shower == me,
        Out = shower == me && figure.IsOut,
        News = host.HasNews,
        Window = host.Window.Name,
        SetUp = host.SetUp?.Name,
        Choices = choices,
    });

    private void Say()
    {
        circle.Mine = said = Card();
        if (ready)
        {
            wire?.Say(said.Write());
        }
    }

    // Right away and not with the next second, so that two of him never come out.
    private void SayChanges()
    {
        if (Card() != said)
        {
            Say();
        }
    }

    // A plugin was turned off.
    private void Gone(string plugin)
    {
        told.Remove(plugin);
        talked.Remove(plugin);
        last = last == plugin ? null : last;
        if (!Shows || !figure.IsOut)
        {
            return;
        }

        if (beside == plugin)
        {
            figure.Vanish();
            beside = me;
        }
        else if (figure.Brings && bringer == plugin)
        {
            figure.BroughtIt();
        }
        else if (figure.Reply?.From == plugin)
        {
            figure.StartOver();
        }
    }

    private CaretakerChoices Chosen() => new()
    {
        Shown = host.Settings.Shown,
        Brings = host.Settings.Brings,
        Outfits = host.Settings.Outfits,
        Size = host.Settings.Size,
        Colour = host.Settings.Colour,
        Quiet = host.Settings.Quiet,
        At = host.Settings.At,
        Corner = host.Settings.Corner,
        CalledBy = host.Settings.CalledBy,
        FavouriteCrop = host.Settings.FavouriteCrop,
        Met = host.Settings.Met,
        ChangedAt = host.Settings.ChangedAt,
        Times = host.Settings.ChangeTimes,
    };

    // The player may have changed something in this plugin.
    private void Notice()
    {
        var now = Chosen();
        if (now == choices)
        {
            return;
        }

        if (now with { Met = choices.Met } == choices)
        {
            choices = now;
            return;
        }

        choices = now.Changed(DateTimeOffset.UtcNow, choices);
        (host.Settings.ChangedAt, host.Settings.ChangeTimes) = (choices.ChangedAt, choices.Times);
        host.Settings.Save();
    }

    // The player changed something in another one.
    private void Take(CaretakerChoices next)
    {
        if (next == choices)
        {
            return;
        }

        var before = choices;
        choices = next;
        var mine = host.Settings;
        (mine.Shown, mine.Brings, mine.Outfits, mine.Size) = (next.Shown, next.Brings, next.Outfits, next.Size);
        (mine.Quiet, mine.At, mine.Met, mine.ChangedAt) = (next.Quiet, next.At, next.Met, next.ChangedAt);
        (mine.Corner, mine.CalledBy, mine.FavouriteCrop) = (next.Corner, next.CalledBy, next.FavouriteCrop);
        mine.ChangeTimes = next.Times;
        mine.Colour = next.Colour ?? mine.Colour;
        mine.Save();
        if (Shows && next.Shown != before.Shown)
        {
            figure.Leave();
        }

        if (Shows && next.Outfits != before.Outfits)
        {
            figure.Dress();
        }
    }
}
