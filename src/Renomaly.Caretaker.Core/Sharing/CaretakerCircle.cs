namespace Renomaly.Caretaker;

/// <summary>Whether a plugin can call Caretaker, and if not, what the player can do about it.</summary>
public enum CaretakerStanding
{
    /// <summary>It can.</summary>
    Ready,

    /// <summary>This plugin is too old for the one that shows him.</summary>
    UpdateThis,

    /// <summary>An EstateKeeper from before he was shared runs, and keeps him to itself.</summary>
    UpdateEstateKeeper,

    /// <summary>Nobody can show him, after a fault.</summary>
    Unable,
}

/// <summary>
/// The plugins with a Caretaker, as one of them knows them, and which of them shows him. Each works that out for itself, and
/// all come to the same answer.
/// </summary>
/// <param name="mine">The card of the plugin this belongs to.</param>
public sealed class CaretakerCircle(CaretakerCard mine)
{
    /// <summary>How many looks in a row a plugin may be silent, a second apart, before it counts as gone.</summary>
    public const int Patience = 3;

    private readonly Dictionary<string, (CaretakerCard Card, int Silent)> others = new(StringComparer.Ordinal);

    /// <summary>Gets or sets this plugin's own card.</summary>
    public CaretakerCard Mine { get; set; } = mine;

    /// <summary>Gets or sets a value indicating whether a plugin from before he was shared runs and shows him itself.</summary>
    public bool Older { get; set; }

    /// <summary>Gets the other plugins that this one understands.</summary>
    public IEnumerable<CaretakerCard> Others => others.Values.Select(o => o.Card).Where(c => Fits(Mine, c)).OrderBy(c => c.Id, StringComparer.Ordinal);

    /// <summary>Gets the names of all plugins that have said something, also those it can't talk to.</summary>
    public IReadOnlySet<string> Heard => others.Keys.Append(Mine.Id).ToHashSet(StringComparer.Ordinal);

    /// <summary>Gets the plugin that shows him, or null when none can.</summary>
    public CaretakerCard? Shows => Older && !Mine.Out && !others.Values.Any(o => o.Card.Out) ? null : Pick([Mine, .. others.Values.Select(o => o.Card)]);

    /// <summary>Gets whether this plugin can call him.</summary>
    public CaretakerStanding Standing => Shows is not { } one ? Older ? CaretakerStanding.UpdateEstateKeeper : CaretakerStanding.Unable
        : Fits(Mine, one) ? CaretakerStanding.Ready : CaretakerStanding.UpdateThis;

    /// <summary>Takes a plugin's card.</summary>
    /// <param name="card">What it says about itself.</param>
    /// <returns>Whether it's new here, and doesn't know this plugin yet.</returns>
    public bool Hear(CaretakerCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (card.Id == Mine.Id)
        {
            return false;
        }

        var isNew = !others.ContainsKey(card.Id);
        others[card.Id] = (card, 0);
        return isNew;
    }

    /// <summary>Gets a plugin's card, or null when it isn't there.</summary>
    /// <param name="id">Its internal name.</param>
    public CaretakerCard? Of(string id) => id == Mine.Id ? Mine : others.TryGetValue(id, out var found) ? found.Card : null;

    /// <summary>A plugin is gone.</summary>
    /// <param name="id">Its internal name.</param>
    /// <returns>Whether it was here.</returns>
    public bool Leave(string id) => others.Remove(id);

    /// <summary>
    /// Another second went by. It counts this plugin's own looks and not the time, because the whole game can stand still
    /// for longer than that while it loads.
    /// </summary>
    /// <returns>The plugins that have been silent for too long. They're gone.</returns>
    public IReadOnlyList<string> Tick()
    {
        List<string> gone = [];
        foreach (var (id, (card, silent)) in others.ToList())
        {
            if (silent >= Patience)
            {
                others.Remove(id);
                gone.Add(id);
            }
            else
            {
                others[id] = (card, silent + 1);
            }
        }

        return gone;
    }

    /// <summary>
    /// Finds which plugin shows him: the one where he's out, so that he never vanishes in the middle of an answer, then the
    /// newest, then the one that has him, then the first by name.
    /// </summary>
    /// <param name="cards">All plugins.</param>
    public static CaretakerCard? Pick(IEnumerable<CaretakerCard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);
        return cards.Where(c => c.Able).OrderByDescending(c => c.Out).ThenByDescending(c => c.Version).ThenByDescending(c => c.Holds).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
    }

    /// <summary>Whether two plugins understand each other.</summary>
    /// <param name="one">One of them.</param>
    /// <param name="other">The other one.</param>
    public static bool Fits(CaretakerCard one, CaretakerCard other)
    {
        ArgumentNullException.ThrowIfNull(one);
        ArgumentNullException.ThrowIfNull(other);
        return one.Protocol >= other.Oldest && other.Protocol >= one.Oldest;
    }
}
