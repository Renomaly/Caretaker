namespace Renomaly.Caretaker;

/// <summary>
/// EstateKeeper had Caretaker before he was shared, from Release 19 on. Such a version knows nothing of the others, so none
/// of them may show a second one beside it. A version that shares him always says so.
/// </summary>
public static class OlderCaretaker
{
    /// <summary>The first published version he was in.</summary>
    public static readonly Version Since = new(0, 1, 0, 1065);

    private const string Name = "EstateKeeper";

    /// <summary>Whether such a version runs.</summary>
    /// <param name="plugins">Every installed plugin's internal name, whether it's loaded, and its version.</param>
    /// <param name="heard">The plugins that share him.</param>
    /// <param name="pauses">Asks a copy of EstateKeeper whether it's paused, beside another copy. May fail.</param>
    public static bool Runs(IEnumerable<(string Name, bool Loaded, Version? Version)> plugins, IReadOnlySet<string> heard, Func<string, bool> pauses)
    {
        ArgumentNullException.ThrowIfNull(plugins);
        ArgumentNullException.ThrowIfNull(heard);
        ArgumentNullException.ThrowIfNull(pauses);
        return plugins.Any(p => p.Loaded && !heard.Contains(p.Name) && Has(p.Name, p.Version) && !Asks(p.Name));

        bool Asks(string name)
        {
            try
            {
                return pauses(name);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // The copies for developers and for tests don't count their versions the same way. They're told by what comes after the
    // name, so that a published plugin never holds their full names.
    private static bool Has(string name, Version? version) => name.StartsWith(Name, StringComparison.Ordinal) && name[Name.Length..] switch
    {
        "" => version is null || version >= Since,
        "Dev" or "QA" => true,
        _ => false,
    };
}
