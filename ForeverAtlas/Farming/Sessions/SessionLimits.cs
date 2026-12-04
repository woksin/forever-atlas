namespace ForeverAtlas.Farming.Sessions;

/// <summary>
/// Bounds for manual and imported session entries, so sums stay far inside a 64-bit copper amount.
/// </summary>
static class SessionLimits
{
    // One million gold per entry.
    public const long MaxCopperPerEntry = 10_000_000_000;
    public const int MaxQuantityPerEntry = 1_000_000;
    public const int MaxTextLength = 500;
    public const int MaxItemNameLength = 120;
    public const int MaxLinesPerSession = 500;
}
