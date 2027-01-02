using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using Dalamud.Game.Command;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace CaretakerGuest;

/// <summary>What the player chose for Caretaker, as this plugin keeps it.</summary>
public sealed class GuestConfiguration : IPluginConfiguration
{
    public int Version { get; set; }

    public bool Shown { get; set; } = true;

    public bool Brings { get; set; }

    public bool Outfits { get; set; } = true;

    public int Size { get; set; } = 100;

    public CaretakerColour Colour { get; set; }

    public bool Met { get; set; }

    public bool Quiet { get; set; }

    public Vector2? At { get; set; }

    public Vector2? Corner { get; set; }

    public string? CalledBy { get; set; }

    public string? FavouriteCrop { get; set; }

    public long ChangedAt { get; set; }

    public string? ChangeTimes { get; set; }
}

/// <summary>
/// A second plugin with Caretaker, so that sharing him can be tested in the game before Curio has him: it calls him, answers a
/// few made-up questions, brings a reminder, and can pretend to be older, newer or broken.
/// </summary>
public sealed class GuestPlugin : IDalamudPlugin, ICaretakerHost, ICaretakerSettings
{
    private const string Command = "/guest";

    private readonly IDalamudPluginInterface pi;
    private readonly IFramework framework;
    private readonly ITextureProvider textures;
    private readonly IPluginLog log;
    private readonly ICommandManager commands;
    private readonly IObjectTable objects;
    private readonly WindowSystem windows = new("CaretakerGuest");
    private readonly GuestConfiguration configuration;
    private readonly GuestWindow window;
    private readonly CaretakerFonts fonts;
    private string? news;

    public GuestPlugin(IDalamudPluginInterface pi, IFramework framework, ITextureProvider textures, IPluginLog log, ICommandManager commands, IObjectTable objects, IDataManager data)
    {
        (this.pi, this.framework, this.textures, this.log, this.commands, this.objects) = (pi, framework, textures, log, commands, objects);
        configuration = pi.GetPluginConfig() as GuestConfiguration ?? new GuestConfiguration();
        fonts = new CaretakerFonts(pi.UiBuilder.FontAtlas, data, log);
        GuestLook = new GuestLook(fonts);
        window = new GuestWindow(this);
        windows.AddWindow(window);
        Caretaker = Make();
        commands.AddHandler(Command, new CommandInfo((_, _) => window.Toggle()) { HelpMessage = "Open the pretend plugin that shares Caretaker." });
        pi.UiBuilder.Draw += Draw;
        pi.UiBuilder.OpenMainUi += window.Toggle;
    }

    public CaretakerShare Caretaker { get; private set; }

    public int Likes { get; private set; }

    /// <summary>
    /// Gets which Caretaker is really loaded. The card asks its own DLL, while <see cref="CaretakerCard.Newest"/> was copied in
    /// here when this plugin was built: they differ when the game still has an older DLL in memory.
    /// </summary>
    public static int Loaded { get; } = new CaretakerCard(string.Empty, string.Empty).Version;

    /// <summary>Gets which Caretaker it tells the others it has, since it was last loaded.</summary>
    public int Says { get; private set; }

    /// <summary>Gets or sets how many versions ahead of the real one it says it is.</summary>
    public int Ahead { get; set; }

    /// <summary>Gets or sets a value indicating whether it says that others are too old for it.</summary>
    public bool OnlyNew { get; set; }

    /// <summary>Gets what this plugin adds to his look.</summary>
    public GuestLook GuestLook { get; }

    public string Name => "Caretaker Guest";

    public ICaretakerSettings Settings => this;

    public ICaretakerLook Look => GuestLook;

    public ICaretakerWindow Window => window;

    public ICaretakerWindow? SetUp => null;

    public bool Busy => false;

    public bool Away => objects.LocalPlayer?.OnlineStatus.RowId == 17;

    public bool HasNews => news is not null;

#if TEST_COMMANDS
    public ICaretakerTests? Tests => null;

#endif
    public bool Shown { get => configuration.Shown; set => configuration.Shown = value; }

    public bool Brings { get => configuration.Brings; set => configuration.Brings = value; }

    public bool Outfits { get => configuration.Outfits; set => configuration.Outfits = value; }

    public int Size { get => configuration.Size; set => configuration.Size = value; }

    public CaretakerColour Colour { get => configuration.Colour; set => configuration.Colour = value; }

    public bool Met { get => configuration.Met; set => configuration.Met = value; }

    public bool Quiet { get => configuration.Quiet; set => configuration.Quiet = value; }

    public Vector2? At { get => configuration.At; set => configuration.At = value; }

    public Vector2? Corner { get => configuration.Corner; set => configuration.Corner = value; }

    public string? CalledBy { get => configuration.CalledBy; set => configuration.CalledBy = value; }

    public string? FavouriteCrop { get => configuration.FavouriteCrop; set => configuration.FavouriteCrop = value; }

    public long ChangedAt { get => configuration.ChangedAt; set => configuration.ChangedAt = value; }

    public string? ChangeTimes { get => configuration.ChangeTimes; set => configuration.ChangeTimes = value; }

    public void Save() => pi.SavePluginConfig(configuration);

    /// <summary>Loads its Caretaker anew, as after an update.</summary>
    public void Reload()
    {
        Caretaker.Dispose();
        GuestLook.Fails = false;
        Caretaker = Make();
    }

    public void MakeNews() => news = "The *lamp|lamp* won a prize!";

    public CaretakerClaim Claim(string words) => Of(words) switch
    {
        null => CaretakerClaim.No,
        "maybe" => CaretakerClaim.Maybe,
        _ => CaretakerClaim.Sure,
    };

    public CaretakerReply To(string words) => Of(words) switch
    {
        "lamp" => new("The lamp is *here|lamp*. The switch is *beside it|switch*.")
        {
            Rows = [new("The lamp", FontAwesomeIcon.Lightbulb) { Keys = ["lamp"], Note = "Point at me" }, new("The switch", FontAwesomeIcon.ToggleOn) { Keys = ["switch"], Run = Like }],
            Main = new("Like it", FontAwesomeIcon.Heart, Like),
            Other = new("Fail", FontAwesomeIcon.Bug, () => throw new InvalidOperationException("This button always fails.")),
            Chips = [new("What takes a while?", FontAwesomeIcon.Question, () => Caretaker.Ask("What takes a while?"))],
        },
        "while" => WhileReply(),
        "harvest" => new("This is the pretend plugin's harvest. It isn't real.") { Looks = false },
        "maybe" => new("The pretend plugin says maybe.") { Looks = false },
        _ => new("The pretend plugin doesn't know that.") { Unsure = true },
    };

    public void Interrupt()
    {
    }

    public string? CropCalled(string name) => null;

    public CaretakerReply Greeting() => new("Hello from the pretend plugin! What would you like to know?")
    {
        Looks = false,
        Rows = [.. new[] { "Where's the lamp?", "What takes a while?", "What's ready to harvest?" }.Select(q => new CaretakerRow(q, FontAwesomeIcon.Question) { Run = () => Caretaker.Ask(q) })],
    };

    public CaretakerReply Failed(Exception error)
    {
        log.Error(error, "The pretend plugin's Caretaker couldn't answer.");
        return new("Something went wrong in the pretend plugin.") { Unsure = true };
    }

    public CaretakerReply Explain(string? tip, string? key) => new($"The pretend plugin explains: {Speech.Plain((tip ?? key ?? "nothing").TrimEnd('.'))}.") { Looks = false };

    public void Forget()
    {
    }

    public void LookForNews()
    {
    }

    public (CaretakerReply Says, string About) ShareNews()
    {
        var says = news ?? "Nothing new.";
        news = null;
        return (new(says) { Looks = false, Mood = CaretakerAct.Dance }, "Pretend news");
    }

    public void ForgetNews() => news = null;

    public void Dispose()
    {
        pi.UiBuilder.Draw -= Draw;
        pi.UiBuilder.OpenMainUi -= window.Toggle;
        commands.RemoveHandler(Command);
        windows.RemoveAllWindows();
        Caretaker.Dispose();
        fonts.Dispose();
        CaretakerLight.Shutdown();
    }

    private static CaretakerReply WhileReply()
    {
        var until = Environment.TickCount64 + 2_500;
        return new("I couldn't find out.") { Once = () => Environment.TickCount64 > until ? new("It took two and a half seconds.") { Looks = false } : null };
    }

    private static string? Of(string words) => words.ToLowerInvariant() switch
    {
        var w when w.Contains("lamp", StringComparison.Ordinal) => "lamp",
        var w when w.Contains("takes a while", StringComparison.Ordinal) => "while",
        var w when w.Contains("ready to harvest", StringComparison.Ordinal) => "harvest",
        var w when w.Contains("pretend", StringComparison.Ordinal) => "maybe",
        _ => null,
    };

    private void Like()
    {
        Likes++;
        Caretaker.Tell(new($"Liked, {Likes} so far.") { Looks = false, Glad = true });
    }

    // What was set counts from the next load on, not from the moment it's changed.
    private CaretakerShare Make()
    {
        var (ahead, only) = (Ahead, OnlyNew ? 1 : 0);
        Says = Loaded + ahead;
        return new(this, textures, log, new DalamudWire(pi, framework), c => c with { Version = c.Version + ahead, Protocol = c.Protocol + only, Oldest = c.Oldest + only });
    }

    private void Draw()
    {
        windows.Draw();
        Caretaker.Draw();
    }
}

/// <summary>Its window: a button for Caretaker, two things his lantern can light, and the ways it can pretend.</summary>
public sealed class GuestWindow(GuestPlugin plugin) : Window("Caretaker Guest###caretaker-guest"), ICaretakerWindow
{
    private Vector2 at;
    private Vector2 size;
    private bool inGame;

    string ICaretakerWindow.Name => WindowName;

    Vector2 ICaretakerWindow.At => at;

    public (Vector2 At, Vector2 Size)? Place => IsOpen ? (at, size) : null;

    public (Vector2 At, Vector2 Size)? Screen => inGame ? (ImGui.GetMainViewport().WorkPos, ImGui.GetMainViewport().WorkSize) : null;

    public override void Draw()
    {
        (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        inGame = ImGui.GetWindowViewport().ID == ImGui.GetMainViewport().ID;
        var caretaker = plugin.Caretaker;
        var standing = caretaker.Standing;
        var clicked = ImGui.Button(standing switch
        {
            CaretakerStanding.UpdateThis => "Update Caretaker Guest",
            CaretakerStanding.UpdateEstateKeeper => "Update EstateKeeper",
            CaretakerStanding.Unable => "Try Caretaker again",
            _ => caretaker.IsOut ? "Send Caretaker back" : "Ask Caretaker",
        });
        var face = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        caretaker.FaceIs(face);
        if (clicked)
        {
            caretaker.Toggle(face);
        }

        ImGui.SameLine();
        ImGui.TextUnformatted(caretaker.Shows ? "This plugin shows him." : "Another plugin shows him, or nobody.");
        ImGui.Separator();
        Thing("lamp", "The lamp", "A lamp that does nothing.");
        Thing("switch", "The switch", "A switch for the lamp. It does nothing either.");
        ImGui.TextUnformatted($"Likes: {plugin.Likes}");
        ImGui.Separator();
        if (ImGui.Button("Bring a reminder"))
        {
            caretaker.Bring(new("This is the pretend plugin's *reminder*.") { Looks = false, Main = new("Done", FontAwesomeIcon.Check, caretaker.BroughtIt) }, "Reminder");
        }

        ImGui.SameLine();
        if (ImGui.Button("Make news"))
        {
            plugin.MakeNews();
        }

        var changed = false;
        var (shown, outfits, percent) = (plugin.Shown, plugin.Outfits, plugin.Size);
        if (ImGui.Checkbox("Show Caretaker", ref shown))
        {
            (plugin.Shown, changed) = (shown, true);
        }

        if (ImGui.Checkbox("Seasonal outfits", ref outfits))
        {
            (plugin.Outfits, changed) = (outfits, true);
        }

        if (ImGui.SliderInt("Size", ref percent, CaretakerPlace.Smallest, CaretakerPlace.Largest))
        {
            caretaker.Resize(percent);
        }

        if (changed || ImGui.IsItemDeactivatedAfterEdit())
        {
            plugin.Save();
            caretaker.Dress();
        }

        if (CaretakerSwatches.Draw(plugin.Colour) is { } colour)
        {
            caretaker.Paint(colour);
        }

        ImGui.Separator();
        ImGui.TextUnformatted($"Caretaker loaded: {GuestPlugin.Loaded}. Built with: {CaretakerCard.Newest}. Says it is: {plugin.Says}.");
        if (GuestPlugin.Loaded != CaretakerCard.Newest)
        {
            ImGui.TextUnformatted("The game still has an older DLL in memory. Restart the game.");
        }

        ImGui.TextUnformatted("Pretend to be another version, then load it again:");
        var (ahead, only) = (plugin.Ahead, plugin.OnlyNew);
        if (ImGui.SliderInt("Versions ahead", ref ahead, -1, 3))
        {
            plugin.Ahead = ahead;
        }

        if (ImGui.Checkbox("Too new for the others", ref only))
        {
            plugin.OnlyNew = only;
        }

        if (ImGui.Button("Load again"))
        {
            plugin.Reload();
        }

        ImGui.SameLine();
        if (ImGui.Button("Break him"))
        {
            plugin.GuestLook.Fails = true;
        }

        caretaker.Light.DrawOver(at, at + new Vector2(0, ImGui.GetFrameHeight()), at + size);
    }

    private void Thing(string key, string words, string tip)
    {
        ImGui.Button(words, new Vector2(160, 40) * ImGuiHelpers.GlobalScale);
        plugin.Caretaker.Light.Spot(key, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (ImGui.IsItemHovered() && !CaretakerLight.Takes(tip))
        {
            ImGui.SetTooltip(tip);
        }
    }
}
