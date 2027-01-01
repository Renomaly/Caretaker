namespace Renomaly.Caretaker;

/// <summary>What a plugin says about a question once it has read it.</summary>
public enum CaretakerClaim
{
    /// <summary>It's nothing the plugin knows about.</summary>
    No,

    /// <summary>It could be about something of the plugin's.</summary>
    Maybe,

    /// <summary>It's about something of the plugin's.</summary>
    Sure,

    /// <summary>It goes on from the answer before, so it's the plugin's when that answer was.</summary>
    Follows,

    /// <summary>It's small talk, or a wish for another job or size. That's Caretaker himself: the plugin he's beside speaks for him if it can.</summary>
    Himself,

    /// <summary>It's for every plugin: "What should I do now?"</summary>
    Everyone,
}

/// <summary>Finds which plugin answers a question.</summary>
public static class CaretakerClaims
{
    /// <summary>Finds who answers.</summary>
    /// <param name="claims">What each plugin says about it. The one that shows him comes first.</param>
    /// <param name="last">The plugin that gave the answer before, or null.</param>
    /// <param name="beside">The plugin whose window he's beside.</param>
    /// <returns>One plugin, or several when only the player can tell.</returns>
    public static IReadOnlyList<string> Decide(IReadOnlyList<(string Id, CaretakerClaim Claim)> claims, string? last, string beside)
    {
        ArgumentNullException.ThrowIfNull(claims);
        if (claims.Any(c => c.Id == last && c.Claim == CaretakerClaim.Follows))
        {
            return [last!];
        }

        if (Those(CaretakerClaim.Himself) is { Count: > 0 } himself)
        {
            return [Nearest(himself)];
        }

        if (Those(CaretakerClaim.Sure) is { Count: > 0 } sure)
        {
            return sure;
        }

        foreach (var claim in (CaretakerClaim[])[CaretakerClaim.Everyone, CaretakerClaim.Maybe, CaretakerClaim.Follows])
        {
            if (Those(claim) is { Count: > 0 } some)
            {
                return [Nearest(some)];
            }
        }

        // Nobody knows, and the one he's beside says so.
        return [claims.Any(c => c.Id == beside) ? beside : claims[0].Id];

        string Nearest(List<string> some) => some.Contains(beside) ? beside : some[0];

        List<string> Those(CaretakerClaim claim) => [.. claims.Where(c => c.Claim == claim).Select(c => c.Id)];
    }
}
