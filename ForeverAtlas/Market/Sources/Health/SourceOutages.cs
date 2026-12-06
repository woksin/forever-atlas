namespace ForeverAtlas.Market.Sources.Health;

/// <summary>Derives outages from the last refresh, not from the age of a stored quote.</summary>
internal sealed class SourceOutages(IEnumerable<SourceHealth> health)
{
    internal SourceHealth[] Failures { get; } = [.. health.Where(row => !row.IsFixture)
        .GroupBy(row => row.ProviderId).SelectMany(ActiveFailures)];

    internal bool Affects(MarketKey market, ProviderId source) => Failures.Any(row => row.ProviderId == source &&
        (row.MarketKey == MarketKey.NotSet || row.MarketKey == market));

    static IEnumerable<SourceHealth> ActiveFailures(IEnumerable<SourceHealth> provider)
    {
        var rows = provider.ToArray();
        var discoveredAt = rows.Where(row => row.MarketKey != MarketKey.NotSet).Max(row => (DateTimeOffset?)row.LastAttemptAt);
        return rows.Where(row => row.ConsecutiveFailures > 0 &&
            (row.MarketKey != MarketKey.NotSet || discoveredAt is null || row.LastAttemptAt > discoveredAt));
    }
}
