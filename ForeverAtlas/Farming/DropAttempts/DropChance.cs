namespace ForeverAtlas.Farming.DropAttempts;

/// <summary>
/// A per-attempt drop chance entered by the player. It is never a shipped or official rate.
/// </summary>
static class DropChance
{
    internal static bool IsValid(double? chance) => chance is null or (> 0 and <= 1);

    /// <summary>
    /// Chance of at least one drop in the given attempts, assuming independent attempts at the estimated chance.
    /// </summary>
    /// <param name="chance">The player's per-attempt estimate; null when unknown.</param>
    /// <param name="attempts">Attempts counted so far.</param>
    /// <returns>1-(1-p)^n, or null while the chance is unknown.</returns>
    internal static double? SeenByNow(double? chance, int attempts) =>
        chance is { } p ? 1 - Math.Pow(1 - p, Math.Max(0, attempts)) : null;
}
