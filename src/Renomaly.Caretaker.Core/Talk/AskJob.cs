namespace Renomaly.Caretaker;

/// <summary>A job or class of the game.</summary>
/// <param name="Id">The game's number for it.</param>
/// <param name="Name">What the game calls it, such as "White Mage".</param>
/// <param name="Short">Its three letters, such as "WHM".</param>
public sealed record AskJob(int Id, string Name, string Short);
