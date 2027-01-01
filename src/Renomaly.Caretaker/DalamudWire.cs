using Dalamud.Interface;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Renomaly.Caretaker;

/// <summary>The plugins reach each other through Dalamud's own way for plugins to talk. Nothing leaves the player's computer.</summary>
public sealed class DalamudWire : ICaretakerWire
{
    private const string Cards = "Renomaly.Caretaker.Card";
    private const string Requests = "Renomaly.Caretaker.Ask.";
    private const int EveryMs = 1_000;

    private readonly IDalamudPluginInterface pi;
    private readonly IFramework framework;
    private readonly ICallGateProvider<string, object> says;
    private readonly ICallGateSubscriber<string, object> hears;
    private readonly ICallGateProvider<string, string> answers;
    private readonly Dictionary<string, ICallGateSubscriber<string, string>> others = new(StringComparer.Ordinal);
    private long next;
    private bool started;

    /// <summary>Initializes a new instance of the <see cref="DalamudWire"/> class.</summary>
    /// <param name="pi">The plugin's interface to Dalamud.</param>
    /// <param name="framework">The game's own thread, for the look once a second.</param>
    public DalamudWire(IDalamudPluginInterface pi, IFramework framework)
    {
        ArgumentNullException.ThrowIfNull(pi);
        ArgumentNullException.ThrowIfNull(framework);
        (this.pi, this.framework) = (pi, framework);
        says = pi.GetIpcProvider<string, object>(Cards);
        hears = pi.GetIpcSubscriber<string, object>(Cards);
        answers = pi.GetIpcProvider<string, string>(Requests + pi.InternalName);
        framework.Update += OnUpdate;
    }

    /// <inheritdoc/>
    public string Me => pi.InternalName;

    /// <inheritdoc/>
    public Action? Ticks { get; set; }

    /// <inheritdoc/>
    public Action<string>? Hears { get; set; }

    /// <inheritdoc/>
    public Func<string, string>? Answers { get; set; }

    /// <inheritdoc/>
    public void Say(string text)
    {
        if (started)
        {
            says.SendMessage(text);
        }
    }

    /// <inheritdoc/>
    public string? Ask(string plugin, string text)
    {
        if (!others.TryGetValue(plugin, out var other))
        {
            others[plugin] = other = pi.GetIpcSubscriber<string, string>(Requests + plugin);
        }

        try
        {
            return other.HasFunction ? other.InvokeFunc(text) : null;
        }
        catch (Exception)
        {
            // It was turned off in the meantime, which counts the same as not being there.
            return null;
        }
    }

    /// <inheritdoc/>
    public bool OlderRuns(IReadOnlySet<string> heard) =>
        OlderCaretaker.Runs(pi.InstalledPlugins.Select(p => (p.InternalName, p.IsLoaded, (Version?)p.Version)), heard, name => pi.GetIpcSubscriber<bool>(name + ".Instance.StandingBy").InvokeFunc());

    /// <inheritdoc/>
    public bool HasEstateKeeper => HomeQuestions.IsInstalled(pi.InstalledPlugins.Select(p => p.InternalName));

    /// <inheritdoc/>
    public bool FindsPlugins => !pi.IsDev && pi.SourceRepository.Contains("Renomaly/Renomaly-Plugins", StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public void ShowPlugin(string plugin) => pi.OpenPluginInstallerTo(PluginInstallerOpenKind.AllPlugins, plugin);

    /// <inheritdoc/>
    public void Dispose()
    {
        framework.Update -= OnUpdate;
        if (started)
        {
            hears.Unsubscribe(OnHeard);
            answers.UnregisterFunc();
            started = false;
        }

        (Ticks, Hears, Answers) = (null, null, null);
        others.Clear();
    }

    // A plugin is made on a thread of its own, and the others mustn't be spoken to from there. So it starts with the first look.
    private void OnUpdate(IFramework fw)
    {
        var now = Environment.TickCount64;
        if (now < next)
        {
            return;
        }

        next = now + EveryMs;
        if (!started)
        {
            started = true;
            answers.RegisterFunc(OnAsked);
            hears.Subscribe(OnHeard);
        }

        Ticks?.Invoke();
    }

    private string OnAsked(string text) => Answers?.Invoke(text) ?? string.Empty;

    private void OnHeard(string text) => Hears?.Invoke(text);
}
