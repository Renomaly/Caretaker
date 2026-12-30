namespace Renomaly.Caretaker;

/// <summary>What something means for the player. Which colour that has is the plugin's to say.</summary>
public enum Tone
{
    /// <summary>There's nothing to do about it. It has the colour of the words around it.</summary>
    Plain,

    /// <summary>Open to the player now, done, or good news.</summary>
    Good,

    /// <summary>Under way, later, or somewhere else for now. How it ends isn't known yet.</summary>
    Pending,

    /// <summary>An estimate, which nobody has seen yet.</summary>
    Estimate,

    /// <summary>Something the player should look at.</summary>
    Attention,

    /// <summary>Lost or about to be, or not possible.</summary>
    Lost,

    /// <summary>The one to go for: the plot a character enters for, or has won.</summary>
    Pick,
}
