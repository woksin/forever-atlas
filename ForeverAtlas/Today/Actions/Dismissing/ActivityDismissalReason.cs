namespace ForeverAtlas.Today.Actions.Dismissing;

/// <summary>
/// Why the player dismissed a suggestion. The values are stored in activity history.
/// </summary>
public enum ActivityDismissalReason
{
    PriceLooksWrong = 1,
    NotPlanned = 2,
    TooFar = 3,
    NotWorthMyTime = 4
}
