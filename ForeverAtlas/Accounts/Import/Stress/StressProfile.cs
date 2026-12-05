namespace ForeverAtlas.Accounts.Import.Stress;

/// <summary>
/// The size of a synthetic stress workspace (B-390). <see cref="Full"/> is the workspace the performance budget is
/// measured against; <see cref="Smoke"/> is small enough to check the generator itself.
/// </summary>
/// <param name="Characters">Characters in the workspace.</param>
/// <param name="StacksPerSection">Stacks in each character's bags and again in its bank.</param>
/// <param name="DistinctItems">Distinct synthetic items the stacks are drawn from.</param>
/// <param name="HistoryWeeks">Earlier weekly imports, each observing every character's currency.</param>
/// <param name="MarketItems">Items priced in the synthetic stress market.</param>
/// <param name="MarketDays">Days of daily price observations per market item.</param>
/// <param name="LedgerEntriesPerDay">Ledger entries per day over the market period.</param>
public record StressProfile(
    int Characters,
    int StacksPerSection,
    int DistinctItems,
    int HistoryWeeks,
    int MarketItems,
    int MarketDays,
    int LedgerEntriesPerDay)
{
    /// <summary>60 characters, 300,000 stacks, two years of weekly imports, daily prices and ledger entries.</summary>
    public static readonly StressProfile Full = new(60, 2_500, 2_000, 104, 500, 730, 8);

    /// <summary>A few hundred rows, for checking that the generator works at all.</summary>
    public static readonly StressProfile Smoke = new(4, 50, 40, 4, 10, 14, 2);

    /// <summary>Stacks across every character's bags and bank.</summary>
    public long Stacks => (long)Characters * StacksPerSection * 2;

    /// <summary>Price observations across the market period.</summary>
    public long PriceObservations => (long)MarketItems * MarketDays;

    /// <summary>Whether the profile stays inside what an import section and the market period allow.</summary>
    public bool IsValid => new (int Value, int Least, int Most)[]
    {
        (Characters, 1, 200),
        (StacksPerSection, 1, Importing.ImportAccountExportValidator.MaximumSectionRows),
        (DistinctItems, 1, 20_000),
        (HistoryWeeks, 0, 520),
        (MarketItems, 0, 5_000),
        (MarketDays, 0, 3_650),
        (LedgerEntriesPerDay, 0, 100)
    }.All(limit => limit.Value >= limit.Least && limit.Value <= limit.Most);

    /// <summary>Finds a named profile.</summary>
    /// <param name="name">"full" or "smoke"; nothing means full.</param>
    /// <returns>The profile, or null for an unknown name.</returns>
    public static StressProfile? Named(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        null or "" or "full" => Full,
        "smoke" => Smoke,
        _ => null
    };
}
