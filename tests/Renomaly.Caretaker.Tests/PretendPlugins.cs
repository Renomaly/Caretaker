using System.Numerics;
using Dalamud.Interface;

namespace Renomaly.Caretaker.Tests;

/// <summary>A game with several plugins in it, which reach each other the way they do through Dalamud: at once, on one thread.</summary>
internal sealed class PretendGame
{
    private readonly List<PretendPlugin> all = [];

    /// <summary>Gets or sets a value indicating whether an EstateKeeper from before he was shared runs.</summary>
    public bool OldEstateKeeper { get; set; }

    /// <summary>Gets or sets a value indicating whether EstateKeeper is installed but turned off.</summary>
    public bool EstateKeeperIsOff { get; set; }

    /// <summary>Gets or sets a value indicating whether the plugins came from Renomaly's list.</summary>
    public bool FromTheList { get; set; } = true;

    /// <summary>Gets what was searched for in Dalamud's installer.</summary>
    public List<string> Searched { get; } = [];

    /// <summary>Gets everything that went wrong in a plugin's Caretaker.</summary>
    public List<string> Troubles { get; } = [];

    /// <summary>Gets the figure that's shown.</summary>
    public PretendFigure Shower => all.Single(p => p.Share.Shows).Figure;

    /// <summary>Loads a plugin. Its first look at the others comes with the next second.</summary>
    public PretendPlugin Load(string name, Func<CaretakerCard, CaretakerCard>? poses = null, Action<PretendPlugin>? before = null)
    {
        var plugin = new PretendPlugin(this, name, poses, before);
        all.Add(plugin);
        return plugin;
    }

    /// <summary>Loads a plugin that draws the real figure.</summary>
    public PretendPlugin Load(string name, Func<ICaretakerHost, ICaretakerFigure> makes, ICaretakerLook look, Func<(Vector2 At, Vector2 Size)?> place)
    {
        var plugin = new PretendPlugin(this, name, null, null, makes, look, place);
        all.Add(plugin);
        return plugin;
    }

    public void Unload(PretendPlugin plugin)
    {
        plugin.Share.Dispose();
        all.Remove(plugin);
    }

    /// <summary>A plugin that just stops, without a goodbye.</summary>
    public void Crash(PretendPlugin plugin) => all.Remove(plugin);

    public void Seconds(int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            Tick(Frame);
        }
    }

    public void Tick(Action? after = null)
    {
        foreach (var plugin in all.ToList())
        {
            plugin.Wire.Ticks?.Invoke();
            after?.Invoke();
        }
    }

    public void Frame()
    {
        foreach (var plugin in all.ToList())
        {
            plugin.Share.Draw();
        }

        // Whatever happens, there's never a second one.
        Assert.InRange(all.Count(p => p.Figure.IsOut), 0, 1);
    }

    public void Say(string text)
    {
        foreach (var plugin in all.ToList())
        {
            plugin.Wire.Hears?.Invoke(text);
        }
    }

    public bool Has(string plugin) => all.Exists(p => p.Name == plugin);

    public string? Ask(string plugin, string text) => all.Find(p => p.Name == plugin)?.Wire.Answers?.Invoke(text);
}

/// <summary>A plugin with Caretaker: what it knows, what the player chose there, and what he does in it.</summary>
internal sealed class PretendPlugin : ICaretakerHost, ICaretakerSettings, ICaretakerWindow
{
    public PretendPlugin(PretendGame game, string name, Func<CaretakerCard, CaretakerCard>? poses, Action<PretendPlugin>? before, Func<ICaretakerHost, ICaretakerFigure>? makes = null, ICaretakerLook? look = null, Func<(Vector2 At, Vector2 Size)?>? place = null)
    {
        Name = name;
        Look = look!;
        Places = place ?? (() => (default, new(800, 600)));
        before?.Invoke(this);
        Wire = new PretendWire(game, name);
        Share = new CaretakerShare(this, makes ?? (h => Figure = new PretendFigure(h)), Wire, (error, words) => game.Troubles.Add($"{name}: {words} {error.Message}"), poses);
    }

    public string Name { get; }

    public PretendWire Wire { get; }

    public CaretakerShare Share { get; }

    public PretendFigure Figure { get; private set; } = null!;

    /// <summary>Gets what it says about each question it knows, and its answer.</summary>
    public Dictionary<string, (CaretakerClaim Claim, Func<CaretakerReply> Says)> Knows { get; } = [];

    /// <summary>Gets everything that was done in it.</summary>
    public List<string> Did { get; } = [];

    public string? News { get; set; }

    public ICaretakerSettings Settings => this;

    public ICaretakerLook Look { get; }

    public ICaretakerWindow Window => this;

    string ICaretakerWindow.Name => $"{Name}###{Name}-window";

    public ICaretakerWindow? SetUp => null;

    public bool Busy { get; set; }

    public bool Away { get; set; }

    public bool HasNews => News is not null;

    public bool Shown { get; set; } = true;

    public bool Brings { get; set; }

    public bool Outfits { get; set; } = true;

    public int Size { get; set; } = 100;

    public CaretakerColour Colour { get; set; }

    public bool Met { get; set; }

    public bool Quiet { get; set; }

    Vector2? IMemoryKept.At { get => Put; set => Put = value; }

    public Vector2? Put { get; set; }

    public Vector2? Corner { get; set; }

    public string? CalledBy { get; set; }

    public string? FavouriteCrop { get; set; }

    /// <summary>Gets or sets the one crop it knows.</summary>
    public string? Crop { get; set; }

    public long ChangedAt { get; set; }

    public string? ChangeTimes { get; set; }

    public int Saves { get; private set; }

    Vector2 ICaretakerWindow.At => Place?.At ?? default;

    public Func<(Vector2 At, Vector2 Size)?> Places { get; }

    public (Vector2 At, Vector2 Size)? Place => Places();

    public (Vector2 At, Vector2 Size)? Screen => null;

    public bool IsFocused => false;

#if TEST_COMMANDS
    public ICaretakerTests? Tests => null;

#endif
    public void Save() => Saves++;

    public CaretakerClaim Claim(string words) => Knows.TryGetValue(words, out var known) ? known.Claim : CaretakerClaim.No;

    public CaretakerReply To(string words)
    {
        Did.Add($"asked: {words}");
        return Knows.TryGetValue(words, out var known) ? known.Says() : new($"{Name} doesn't know.") { Unsure = true };
    }

    public void Interrupt() => Did.Add("interrupted");

    public string? CropCalled(string name) => Crop is { } crop && crop.Contains(name, StringComparison.OrdinalIgnoreCase) ? crop : null;

    public CaretakerReply Greeting() => new($"Hello from {Name}!");

    public CaretakerReply Failed(Exception error) => new($"{Name} is sorry.");

    public CaretakerReply Explain(string? tip, string? key) => new($"{Name} explains {tip ?? "-"}, {key ?? "-"}.");

    public void Forget() => Did.Add("forgot");

    public void LookForNews()
    {
    }

    public (CaretakerReply Says, string About) ShareNews()
    {
        var says = News!;
        News = null;
        return (new(says), "News");
    }

    public void ForgetNews() => News = null;

    public PretendPlugin Know(string words, string says, CaretakerClaim claim = CaretakerClaim.Sure)
    {
        Knows[words] = (claim, () => new(says));
        return this;
    }
}

internal sealed class PretendWire(PretendGame game, string me) : ICaretakerWire
{
    public string Me => me;

    public Action? Ticks { get; set; }

    public Action<string>? Hears { get; set; }

    public Func<string, string>? Answers { get; set; }

    public void Say(string text) => game.Say(text);

    public string? Ask(string plugin, string text) => game.Ask(plugin, text);

    public bool OlderRuns(IReadOnlySet<string> heard) => game.OldEstateKeeper && !heard.Contains("EstateKeeper");

    public bool HasEstateKeeper => game.OldEstateKeeper || game.EstateKeeperIsOff || game.Has("EstateKeeper");

    public bool FindsPlugins => game.FromTheList;

    public void ShowPlugin(string plugin) => game.Searched.Add(plugin);

    public void Dispose() => (Ticks, Hears, Answers) = (null, null, null);
}

/// <summary>Does what the figure in the game does, but at once and without a picture.</summary>
internal sealed class PretendFigure(ICaretakerHost host) : ICaretakerFigure
{
    private readonly Memory memory = new(host.Settings, host.CropCalled);
    private CaretakerReply? errand;

    /// <summary>Gets or sets a value indicating whether it fails when it's drawn.</summary>
    public bool Fails { get; set; }

    /// <summary>Gets a value indicating whether he hears that the player is away.</summary>
    public bool Away => host.Away;

    /// <summary>Gets the plugin whose window he's beside.</summary>
    public string Beside => host.Name;

    public PretendLantern Light { get; } = new();

    public bool IsOut { get; private set; }

    public ICaretakerLantern Lantern => Light;

    public Vector2 Flame => new(5, 6);

    public CaretakerReply? Reply { get; private set; }

    public string Says => Reply?.Says.Text ?? string.Empty;

    public string About { get; private set; } = string.Empty;

    public CaretakerSeason Wears => CaretakerSeason.None;

    public bool MayCome => !IsOut && host.Settings is { Shown: true, Brings: true } && !host.Busy;

    public bool Brings => IsOut && errand is not null && ReferenceEquals(Reply, errand);

    public bool Heard => IsOut;

    public bool TellsResults => host.Settings.Shown && (IsOut || MayCome);

    public (Vector2 From, Vector2 To)? Covers => Brings ? (new(1, 2), new(3, 4)) : null;

    public Vector2? Face { get; private set; }

    public void Toggle(Vector2 face)
    {
        Face = face;
        if (IsOut)
        {
            Leave();
        }
        else
        {
            Come();
        }
    }

    public void ComeOver(Vector2 face)
    {
        Vanish();
        Toggle(face);
    }

    public void FaceIs(Vector2 face) => Face = face;

    public void Leave()
    {
        if (IsOut)
        {
            (IsOut, Reply, errand) = (false, null, null);
            Light.Clear();
            host.Forget();
        }
    }

    public void Vanish()
    {
        (IsOut, Reply, errand) = (false, null, null);
        Light.Clear();
        Light.Seek(false);
        host.Forget();
    }

    public void StartOver() => (Reply, errand) = (host.Greeting(), null);

    public void Ask(string words)
    {
        Come();
        Light.Clear();
        Say(Reply?.Hears?.Invoke(words) ?? Remember(memory.Hears(words)) ?? host.To(words));
    }

    private CaretakerReply? Remember(MemoryReply? heard)
    {
        if (heard is null)
        {
            return null;
        }

        host.Interrupt();
        host.Settings.Save();
        return new(heard.Says);
    }

    public void Tell(CaretakerReply next, string about = "")
    {
        Come();
        About = about;
        Say(next);
    }

    public void Meet(Vector2 from) => Tell(new($"Good day! I'm at the top of {host.Name}."));

    public void Bring(CaretakerReply says, string about)
    {
        errand = says;
        Tell(says, about);
    }

    public void Reword(CaretakerReply says) => Reply = errand = says;

    public void BroughtIt() => Leave();

    public void Dress()
    {
    }

    public void Rest()
    {
    }

    public void Draw()
    {
        if (Fails && IsOut)
        {
            throw new InvalidOperationException("No brushes.");
        }

        if (host.HasNews && (IsOut || MayCome))
        {
            var (says, about) = host.ShareNews();
            Bring(says, about);
        }

        if (IsOut && Reply?.Once?.Invoke() is { } known)
        {
            Reply = known;
        }
    }

    public CaretakerFind? Carry()
    {
        Light.Seek(true);
        return Light.Elsewhere?.Invoke();
    }

    public void Drop(CaretakerFind on)
    {
        Light.Seek(false);
        Tell(host.Explain(on.Tip, on.Key));
    }

    public void Dispose() => IsOut = false;

    private void Come()
    {
        if (!IsOut)
        {
            IsOut = true;
            Reply = host.Greeting();
        }
    }

    private void Say(CaretakerReply next)
    {
        Reply = next;
        next.Opens?.Invoke();
        Light.Show([.. next.Says.Marks.SelectMany(m => m.Keys)]);
    }
}

internal sealed class PretendLantern : ICaretakerLantern
{
    private readonly HashSet<string> lights = [];

    public IReadOnlyCollection<string> Lights => lights;

    public IReadOnlyList<string> Pointed { get; private set; } = [];

    public bool Seeks { get; private set; }

    public CaretakerFind? Under { get; set; }

    public Func<CaretakerFind?>? Elsewhere { get; set; }

    public void Show(IReadOnlyList<string> keys) => lights.UnionWith(keys);

    public void Point(IReadOnlyList<string> keys) => Pointed = keys;

    public void Clear() => lights.Clear();

    public void Seek(bool on) => Seeks = on;

    public CaretakerFind? FoundLately() => Under;

    public void DrawSparksOver(Vector2 flame)
    {
    }
}
