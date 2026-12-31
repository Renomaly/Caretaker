using System.Text.RegularExpressions;

namespace Renomaly.Caretaker;

/// <summary>
/// Small talk over several turns: what he said last, so "yes" and "why not?" mean something, and whether he may still ask
/// the player something. It's gone once he goes home. "Causal conversations with users" (Renomaly, 2026-12-31).
/// </summary>
public sealed partial class Conversation
{
    // He's no interviewer.
    private const int MostAsked = 2;

    // How often he has said each line, so a second joke is another one.
    private readonly Dictionary<ChatLine, int> said = [];
    private ChatLine? last;
    private string lastWords = string.Empty;
    private int askedBack;
    private bool listening;

    /// <summary>Gets a value indicating whether his last words were small talk.</summary>
    public bool Chatting => last is not null;

    /// <summary>Finds what he says to words that go on from what he said last: "Yes please", "Why not?".</summary>
    /// <param name="text">What the player wrote.</param>
    /// <returns>The line, or null when it's a question or a remark like any other.</returns>
    public ChatLine? GoesOn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (last is not { Next.Count: > 0 } before)
        {
            return null;
        }

        var words = AskWords.Of(text, new HashSet<string>());
        return Danger(words) ? null : Chatter.Of(words, [.. before.Next.Where(n => n.Only is null || n.Only == lastWords)]);
    }

    /// <summary>
    /// Finds what he says when the player tells him about their day, after he had asked. Ask this before the plugin reads the
    /// words: a story that happens in the morning isn't about Morning Glories.
    /// </summary>
    /// <param name="text">What the player wrote.</param>
    /// <returns>The line, or null when it's a question, a wish, a trouble with the plugin, or small talk with a line of its own.</returns>
    public ChatLine? Tells(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!listening)
        {
            return null;
        }

        var words = AskWords.Of(text, new HashSet<string>());
        var plain = words.Typed;
        if (Danger(words))
        {
            return ChatLines.Serious;
        }

        return Chatter.Of(words) is not null || text.TrimEnd().EndsWith('?') || Asks().IsMatch(plain) || Wants().IsMatch(plain) ? null
            : Grave().IsMatch(plain) ? ChatLines.Sorry
            : Somebody().IsMatch(plain) && Happened().IsMatch(plain) ? Hears(text)
            : null;
    }

    /// <summary>
    /// Finds what he says to a remark that nothing else has an answer to, when he had asked about the player. Ask this only
    /// once the plugin can't read it either. A question isn't a remark, so that one is null.
    /// </summary>
    /// <param name="text">What the player wrote.</param>
    public ChatLine? Hears(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!listening)
        {
            return null;
        }

        var words = AskWords.Of(text, new HashSet<string>());
        var plain = words.Typed;
        return Danger(words) ? ChatLines.Serious
            : Sad().IsMatch(plain) ? ChatLines.Sorry
            : text.TrimEnd().EndsWith('?') || Asks().IsMatch(plain) ? null
            : ChatLines.OverMyRoof;
    }

    /// <summary>Says a line: its next answer in turn, or a question of his own while he may ask one.</summary>
    /// <param name="line">The line that fits what the player wrote.</param>
    /// <param name="snow">Whether there's snow on his roof.</param>
    /// <returns>The line that he says, whose mood and choices count, and its words.</returns>
    public (ChatLine Line, string Says) Say(ChatLine line, bool snow = true)
    {
        ArgumentNullException.ThrowIfNull(line);
        listening = line.Back is not null && askedBack < MostAsked;
        if (listening)
        {
            askedBack++;
            line = line.Back!;
        }

        var before = said.GetValueOrDefault(line);
        said[line] = before + 1;
        last = line;
        lastWords = line.Snowless is { } bare && !snow ? bare : line.Says[before % line.Says.Length];
        return (line, lastWords);
    }

    /// <summary>The player spoke of something else, so "yes" no longer means what he said before.</summary>
    public void Leaves()
    {
        last = null;
        lastWords = string.Empty;
        listening = false;
    }

    /// <summary>Forgets the chat, once he has gone home. Which joke comes next he still knows.</summary>
    public void Forget()
    {
        Leaves();
        askedBack = 0;
    }

    private static bool Danger(AskWords words) => Chatter.Of(words, [ChatLines.Serious]) is not null;

    // Nobody who writes one of these gets a joke for an answer.
    [GeneratedRegex(@"\b(died|dead|dying|death|funeral|passed away|lost my (mum|mom|mother|dad|father|parents?|brother|sister|son|daughter|baby|wife|husband|partner|friend|cat|dog|pet|job|home)|hospital|cancer|sick|ill|divorced?|broke up|breaking up|dumped|fired|laid off|sad|cry|crying|cried|grief|grieving|depress(ed|ing|ion)|lonely|alone|anxious|anxiety|panic|hurts?|hurting|scared|afraid|hopeless|worthless|heartbroken|miserable|awful|terrible|horrible|worst|(?<!not (so |that |too )?)bad|hate)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Sad();

    // Never about a crop.
    [GeneratedRegex(@"\b(funeral|passed away|hospital|cancer|grief|grieving|heartbroken|depressed|crying|cried|divorced?|broke up|laid off)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Grave();

    [GeneratedRegex(@"\b(i|we|he|she|it|they|my|our|me|us|today|yesterday|somebody|someone)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Somebody();

    // What has happened, or what somebody is busy with. "My crops are dying" isn't one: that asks for help.
    [GeneratedRegex(@"\b(?!(?:need|bed|seed|red|speed|feed|shed|weed|indeed|hundred|tired|bored|interested|supposed)\b)[a-z]{2,}ed\b|\b(was|were|had|went|got|did|made|saw|met|came|took|spent|found|ate|drank|slept|woke|fell|felt|won|lost|left|bought|sold|built|ran|sat|read|wrote|told|said|gave|began|started|broke|caught|drove|flew|forgot|heard|kept|knew|sang|swam|taught|thought|threw|wore|grew|hurt|cut|been|done|gone|seen)\b|\b(?:i am|we are) (?!(?:looking|trying|thinking|planning|going|saving|searching|growing|wondering|wanting|hoping|missing|getting|running)\b)[a-z]+ing\b", RegexOptions.CultureInvariant)]
    private static partial Regex Happened();

    // What the player would like, asks halfway through, or reports.
    [GeneratedRegex(@"\b(want|wants|need|needs|would like|looking for|wish|remind|recommend|suggest)\b|\b(what|when|where|which|who|why|how) (?:can|could|should|shall|do|does|did|is|are|was|were|will|would|much|many|long|often)\b|\b(bug|bugs|crash|crashes|crashed|crashing|error|errors|froze|frozen|plugin|button|estatekeeper)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Wants();

    [GeneratedRegex(@"^(?:(?:and|but|so|ok|okay|well|hey|please|caretaker) )*(?:what|when|where|which|who|whose|why|how|can|could|do|does|did|is|are|am|will|would|should|shall|may|show|open|find|tell|give|take|add|remind|watch|help)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Asks();
}
