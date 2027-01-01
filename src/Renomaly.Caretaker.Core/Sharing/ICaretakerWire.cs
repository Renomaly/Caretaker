namespace Renomaly.Caretaker;

/// <summary>What the plugins with a Caretaker reach each other through. Everything happens on the game's own thread.</summary>
public interface ICaretakerWire : IDisposable
{
    /// <summary>Gets this plugin's internal name.</summary>
    string Me { get; }

    /// <summary>Gets or sets what's done about once a second. The first time is when the others can be reached.</summary>
    Action? Ticks { get; set; }

    /// <summary>Gets or sets what takes the texts that any plugin says to all, this one too.</summary>
    Action<string>? Hears { get; set; }

    /// <summary>Gets or sets what answers another plugin's request. It never throws.</summary>
    Func<string, string>? Answers { get; set; }

    /// <summary>Says something to all plugins.</summary>
    /// <param name="text">The text.</param>
    void Say(string text);

    /// <summary>Asks one plugin for something.</summary>
    /// <param name="plugin">Its internal name.</param>
    /// <param name="text">The request.</param>
    /// <returns>What it answers, or null when it isn't there.</returns>
    string? Ask(string plugin, string text);

    /// <summary>Whether an EstateKeeper from before he was shared runs (see <see cref="OlderCaretaker"/>).</summary>
    /// <param name="heard">The plugins that share him.</param>
    bool OlderRuns(IReadOnlySet<string> heard);

    /// <summary>Gets a value indicating whether EstateKeeper is installed, also when it's turned off.</summary>
    bool HasEstateKeeper { get; }

    /// <summary>Gets a value indicating whether the player finds Renomaly's other plugins in Dalamud's installer, because this one came from there.</summary>
    bool FindsPlugins { get; }

    /// <summary>Opens Dalamud's plugin installer with a plugin's name in its search field. It installs nothing.</summary>
    /// <param name="plugin">The name.</param>
    void ShowPlugin(string plugin);
}
