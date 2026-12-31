using System.Numerics;
using System.Text.RegularExpressions;

namespace Renomaly.Caretaker;

/// <summary>What Caretaker does besides speaking, when he's told something about the player or his corner.</summary>
public enum MemoryDoes
{
    /// <summary>He only speaks.</summary>
    Nothing,

    /// <summary>He asks for a name, and what the player writes next is one.</summary>
    AsksName,

    /// <summary>He hops to his corner.</summary>
    GoesToCorner,
}

/// <summary>What he says to it.</summary>
/// <param name="Says">His words.</param>
/// <param name="Does">What he does besides.</param>
/// <param name="Changed">Whether something was learned or forgotten, which has to be kept.</param>
public sealed record MemoryReply(string Says, MemoryDoes Does = MemoryDoes.Nothing, bool Changed = false);

/// <summary>What he remembers. The plugin keeps it with the player's other settings, on their computer.</summary>
public interface IMemoryKept
{
    /// <summary>Gets or sets what the player wants to be called, or null. It never belongs in a log or a bug report.</summary>
    string? CalledBy { get; set; }

    /// <summary>Gets or sets the player's favourite crop, in the plural, or null.</summary>
    string? FavouriteCrop { get; set; }

    /// <summary>Gets or sets where his own corner is on the screen, or null while he has none.</summary>
    Vector2? Corner { get; set; }

    /// <summary>Gets or sets where the player put his feet on the screen, or null for beside the window.</summary>
    Vector2? At { get; set; }
}

/// <summary>
/// What the player tells Caretaker about themselves, and his own little corner. He only knows what he's told, and forgets
/// it when he's asked to. Renomaly approved each of the lines (2026-12-31).
/// </summary>
/// <param name="kept">What he remembers.</param>
/// <param name="crop">Finds a crop by its name and gives it in the plural, or null when there's no such crop.</param>
public sealed partial class Memory(IMemoryKept kept, Func<string, string?> crop)
{
    /// <summary>How many letters fit on the key.</summary>
    public const int LongestName = 20;

    private const string His = "Thavnairian Onion";

    // What he was told or said about the player last, until they speak of something else: "forget that" means this.
    private Told told;

    private enum Told
    {
        Nothing,
        Name,
        Crop,
        Everything,
    }

    private bool KnowsNothing => kept.CalledBy is null && kept.FavouriteCrop is null;

    /// <summary>Gets what he says when he comes out, for a player whose name he knows, or null.</summary>
    public string? Welcome => kept.CalledBy is { } name ? $"Welcome back, {Speech.Plain(name)}. The lantern's lit." : null;

    /// <summary>Finds what he says to words about the player or his corner.</summary>
    /// <param name="text">What the player wrote.</param>
    /// <param name="stands">Whether he's to be seen, so that he can have a corner.</param>
    /// <returns>What he says, or null when it's about something else.</returns>
    public MemoryReply? Hears(string text, bool stands = true)
    {
        ArgumentNullException.ThrowIfNull(text);
        var before = told;
        told = Told.Nothing;
        var words = AskWords.Of(text, new HashSet<string>());
        if (text.Length > 160 || Chatter.Of(words, [ChatLines.Serious]) is not null)
        {
            return null;
        }

        var plain = Kindly().Replace(words.Typed, string.Empty);
        return OfForgetting(plain, before) ?? OfName(text, plain) ?? OfCrop(plain) ?? (stands ? OfCorner(plain, words) : null)
            ?? (WhatHeKnows().IsMatch(plain) ? Recite(Told.Everything, File()) : null);
    }

    // He says what he knows, so "forget that" means it next (DalamudQA, 2026-12-31).
    private MemoryReply Recite(Told what, string says)
    {
        told = what;
        return new(says);
    }

    /// <summary>Reads the player's answer to "What shall I call you?".</summary>
    /// <param name="text">What the player wrote.</param>
    /// <returns>What he says, or null when it isn't a name but a remark or a question.</returns>
    public MemoryReply? HearsName(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var name = Tidy(text);
        var words = name.Split(' ');
        return name.Length == 0 || text.Contains('?') || words.Length > 3 || AskWords.Knows(words[0].ToLowerInvariant()) || Chatter.Of(text) is not null ? null : Learn(name);
    }

    private MemoryReply? OfForgetting(string plain, Told before)
    {
        if (ForgetAll().IsMatch(plain) || (before == Told.Everything && ForgetThat().IsMatch(plain)))
        {
            var nothing = KnowsNothing;
            (kept.CalledBy, kept.FavouriteCrop) = (null, null);
            return nothing ? new("There's nothing to forget. My filing is immaculate.") : new("All forgotten. We can start again from hello.", Changed: true);
        }

        var what = ForgetThat().IsMatch(plain) ? before
            : ForgetName().IsMatch(plain) && kept.CalledBy is not null ? Told.Name
            : ForgetCrop().IsMatch(plain) && kept.FavouriteCrop is not null ? Told.Crop
            : Told.Nothing;
        if (what == Told.Nothing)
        {
            return null;
        }

        if (what == Told.Name)
        {
            kept.CalledBy = null;
        }
        else
        {
            kept.FavouriteCrop = null;
        }

        return new("Forgotten. I never heard a word.", Changed: true);
    }

    private MemoryReply? OfName(string text, string plain)
    {
        if (WhatName().IsMatch(plain))
        {
            return kept.CalledBy is { } known ? Recite(Told.Name, $"{Speech.Plain(known)}, of course. It's on your key.") : new("You've never said. What shall I call you?", MemoryDoes.AsksName);
        }

        // From what was written, as a name keeps its capitals and accents.
        var called = CallMe().Match(text);
        return called.Success && Tidy(called.Groups["name"].Value) is { Length: > 0 } name && !NoName().IsMatch(name) ? Learn(name) : null;
    }

    private MemoryReply Learn(string name)
    {
        if (name.Length > LongestName)
        {
            return new("I'm afraid that won't fit on the key. Something shorter?", MemoryDoes.AsksName);
        }

        kept.CalledBy = char.ToUpperInvariant(name[0]) + name[1..];
        told = Told.Name;
        return new($"{Speech.Plain(kept.CalledBy)} it is. I've put it on your spare key.", Changed: true);
    }

    private MemoryReply? OfCrop(string plain)
    {
        if (WhatCrop().IsMatch(plain))
        {
            return kept.FavouriteCrop is { } known ? Recite(Told.Crop, $"{Speech.Plain(known)}. I never forget a good vegetable. Or a fruit.") : null;
        }

        var match = MyCrop().Match(plain);
        if (!match.Success)
        {
            return null;
        }

        if (crop(match.Groups["crop"].Value) is not { Length: > 0 } found)
        {
            return new("That one isn't in my seed catalogue. Which crop do you mean?");
        }

        (kept.FavouriteCrop, told) = (found, Told.Crop);
        return new(found.StartsWith(His, StringComparison.OrdinalIgnoreCase) ? "The Thavnairian Onion? Mine too. We shall be insufferable about it." : $"{Speech.Plain(found)}? Excellent taste. I'll remember that.", Changed: true);
    }

    private MemoryReply? OfCorner(string plain, AskWords words)
    {
        if (YourCorner().IsMatch(plain))
        {
            if (kept.At is not { } here)
            {
                return new("This spot moves with the window. Carry me somewhere you like, and tell me again.");
            }

            kept.Corner = here;
            return new("My own corner? Oh. I shall need a moment. And possibly a rug.", Changed: true);
        }

        var (goes, likes, leaves) = (GoToCorner().IsMatch(plain), LikesCorner().IsMatch(plain), ForgetCorner().IsMatch(plain));
        if (kept.Corner is not { } corner)
        {
            return goes || likes || leaves ? new("I haven't one yet. Carry me somewhere cosy, and say \"this is your corner\".") : null;
        }

        if (leaves)
        {
            kept.Corner = null;
            return new("Understood. I'll pack my biscuits.", Changed: true);
        }

        if (goes)
        {
            kept.At = corner;
            return new("Gladly. I've missed it.", MemoryDoes.GoesToCorner, Changed: true);
        }

        // Two of his lines wish for a corner, which he has by now.
        var line = likes ? null : Chatter.Of(words);
        return likes ? new("It's the best address in the house.")
            : line is null ? null
            : line == ChatLines.Ambition ? new("I've achieved it. It's just over there, and it's mine.")
            : line == ChatLines.Missing ? new("My corner is settled, so nothing urgent. A second biscuit tin, perhaps.")
            : null;
    }

    private string File() => (kept.CalledBy, kept.FavouriteCrop) switch
    {
        (null, null) => "Only that you're the one with the keys.",
        ({ } name, null) => $"You're {Speech.Plain(name)}. That's the whole file.",
        (null, { } crop) => $"You're fond of {Speech.Plain(crop)}. That's the whole file.",
        ({ } name, { } crop) => $"You're {Speech.Plain(name)}, and you're fond of {Speech.Plain(crop)}. That's the whole file.",
    };

    // Without what ends a sentence, and with one space between its words.
    private static string Tidy(string name) => string.Join(' ', Ends().Replace(name, string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('"', '\'', '“', '”', '‘', '’', '.', '!', ',', ' ');

    private const RegexOptions Plain = RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture;

    [GeneratedRegex(@"^((hey|hi|hello|ok|okay|so|well|and|but|please|caretaker|oh|now|then|can you|could you|will you|would you|do you know|tell me) )+|( (please|caretaker|now|then|thanks|thank you))+$", Plain)]
    private static partial Regex Kindly();

    [GeneratedRegex(@"^(?:(?:hey|hi|hello|ok|okay|so|well|and|but|please|caretaker|oh|actually|no)[ ,.!]+)*(?:(?:(?:can|could|will|would) you |you (?:can|may|could|should) |i (?:want|would like) you to |just )?(?:please )?call me|my (?:nick)?name(?: is|['’]s))\s+(?<name>[^?]+?)\s*\??\s*$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex CallMe();

    [GeneratedRegex(@"[ ,]+(?:from now on|instead|please|then|now|caretaker|thanks|thank you|if you like)[ .!]*$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Ends();

    // "Call me when they're ripe", "call me a taxi".
    [GeneratedRegex(@"^(when|whenever|if|once|later|back|tomorrow|tonight|today|soon|again|at|in|on|after|before|until|about|for|to|by|as|a|an|and|or|not|maybe|anytime|any|anything|whatever|what|something|that|this|it|names?|my|your|on the)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex NoName();

    [GeneratedRegex(@"^(what (is|was) my (nick)?name( again)?|(what|how) do you call me|(do )?you (know|remember) my name|(know|remember) my name|my name|what am i called)$", Plain)]
    private static partial Regex WhatName();

    private const string Favourite = "(favou?rite|fave)( (garden|gardening))? (crop|plant|vegetable|veg|veggie|fruit|seed)";

    [GeneratedRegex($"^(what|which)( crop| one)? (is|was) my {Favourite}( again)?$|^((do )?you )?(know|remember) my {Favourite}$|^my {Favourite}$", Plain)]
    private static partial Regex WhatCrop();

    [GeneratedRegex($"^my {Favourite} (is|are|would be|has to be) (the |a |an )?(?<crop>.+)$|^(?!(what|which|is|are|do|does|how|why|when|where)\\b)(the )?(?<crop>.+?) (is|are) my {Favourite}$", Plain)]
    private static partial Regex MyCrop();

    [GeneratedRegex(@"^(what do you (know|remember|have)( on file)? (about|of|on) me|(do )?you (know|remember) (anything|something) about me|what have you (remembered|written down) about me)$", Plain)]
    private static partial Regex WhatHeKnows();

    [GeneratedRegex(@"^(forget|delete|erase|clear) ((every ?thing|all|what|anything)( that)?( you)?( (know|remember))? (about|of) me|(me|your memory)( completely)?)$", Plain)]
    private static partial Regex ForgetAll();

    [GeneratedRegex(@"^(forget|delete|erase) (that|it|this)( again)?$|^forget i said (that|it|anything)$", Plain)]
    private static partial Regex ForgetThat();

    [GeneratedRegex(@"^(forget|delete|erase) my (nick)?name$|^(do not|stop) call(ing)? me (that|by (my|that) name|by name)( any ?more)?$", Plain)]
    private static partial Regex ForgetName();

    [GeneratedRegex($"^(forget|delete|erase) my {Favourite}$", Plain)]
    private static partial Regex ForgetCrop();

    private const string Corner = "(own )?(little |small |new |very own )*(corner|spot)";

    [GeneratedRegex($"^((this|here|that)( spot| place| corner)? (is|will be|shall be|can be)|make (this|that)) (your {Corner}|yours)( from now on)?$|^(this|here) is (a |the )?{Corner} (for|of) you(r own)?$", Plain)]
    private static partial Regex YourCorner();

    [GeneratedRegex($"^(go|hop|run|walk|get|off|head)( back| off)*( to| in| into) your {Corner}$|^(back )?(to|in|into) your {Corner}$", Plain)]
    private static partial Regex GoToCorner();

    [GeneratedRegex($"^(do )?you (like|love|enjoy) your {Corner}$|^(like|love|enjoy) your {Corner}$|^(how|where) is your {Corner}$|^are you (happy|comfortable|cosy|cozy|settled) in your {Corner}$|^is your {Corner} (nice|good|cosy|cozy|comfortable|ok|okay)$", Plain)]
    private static partial Regex LikesCorner();

    [GeneratedRegex($"^(forget|leave|give up|lose|delete|clear) your {Corner}$|^(this|that|it) is not your {Corner}( any ?more)?$|^you (do not|no longer) have (a|your) {Corner}( any ?more)?$", Plain)]
    private static partial Regex ForgetCorner();
}
