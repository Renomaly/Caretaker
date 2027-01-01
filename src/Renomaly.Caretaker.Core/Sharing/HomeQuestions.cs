using System.Text.RegularExpressions;

namespace Renomaly.Caretaker;

/// <summary>
/// What he says when a plugin is asked about the housing lottery or about homes and no EstateKeeper is there to answer: only
/// when it clearly is such a question, and never in small talk ("only if it fits what they're asking about. And without making
/// it seem like an advert", Renomaly, 2026-12-29).
/// </summary>
public static partial class HomeQuestions
{
    /// <summary>The internal name of the plugin that answers them, and what players call it.</summary>
    public const string Plugin = "EstateKeeper";

    /// <summary>What he says (approved by Renomaly, 2027-01-01).</summary>
    public const string Says = "That's one for *EstateKeeper*, where I look after homes and the lottery. Install it and I can answer you there.";

    /// <summary>Whether it's clearly a question about the lottery or about homes.</summary>
    /// <param name="text">What the player wrote.</param>
    public static bool Is(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = AskWords.Of(text, new HashSet<string>());
        if (Chatter.Of(words) is not null || !(text.Contains('?', StringComparison.Ordinal) || Asks().IsMatch(words.Typed)))
        {
            return false;
        }

        // Typing mistakes only count in "lottery", as other words are too near to these: "pilots" and "plots".
        return Lottery().IsMatch(words.Text)
            || (Plot().IsMatch(words.Typed) && !Story().IsMatch(words.Typed))
            || (House().IsMatch(words.Typed) && Matter().IsMatch(words.Typed));
    }

    /// <summary>Whether EstateKeeper is installed, also when it's turned off, or a copy of it for developers or tests.</summary>
    /// <param name="plugins">Every installed plugin's internal name.</param>
    public static bool IsInstalled(IEnumerable<string> plugins)
    {
        ArgumentNullException.ThrowIfNull(plugins);

        // Told by what comes after the name, so that a published plugin never holds the other copies' full names.
        return plugins.Any(p => p.StartsWith(Plugin, StringComparison.Ordinal) && p[Plugin.Length..] is ("" or "Dev" or "QA"));
    }

    [GeneratedRegex(@"\b(when|what|where|who|which|why|how|is|are|do|does|did|can|could|will|would|should|show|tell|find|list|remind)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Asks();

    [GeneratedRegex(@"\b(lottery|lotteries|lotto)\b|\bnext draw\b", RegexOptions.CultureInvariant)]
    private static partial Regex Lottery();

    [GeneratedRegex(@"\b(plots?|placards?)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Plot();

    [GeneratedRegex(@"\b(story|stories|movie|film|book|msq|quest|quests|expansion|plot (twist|hole|armou?r)s?)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Story();

    [GeneratedRegex(@"\b(houses?|housing|mansions?|cottages?|apartments?|estates?|(my|our|fc) homes?)\b", RegexOptions.CultureInvariant)]
    private static partial Regex House();

    [GeneratedRegex(@"\b(buy|buying|bid|bids|bidding|sale|sell|selling|costs?|prices?|expensive|cheap|cheapest|afford|open|available|vacant|free (house|houses|apartment|apartments)|wards?|districts?|demolish(ed)?|demolition|demo|reclaimed|relocat(e|ing)|own|refund|deposit|entry|entries|lose|visit|visited)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Matter();
}
