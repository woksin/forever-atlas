namespace ForeverAtlas.Forecasting;

public record PriceSeriesKey(MarketKey Market, PriceItemKey Item);

/// <summary>
/// One observation of a series. A null price means the source saw the item but had no price; it is never zero.
/// </summary>
public record PriceObservation(DateTimeOffset ObservedAt, long? PriceCopper);

public record PriceSeriesDescriptor(MarketKey Market, string MarketName, PriceItemKey Item, string ItemName, bool IsFixture);

/// <summary>
/// The observations of one series, oldest first, within the window the source still retains.
/// </summary>
/// <param name="Key">The series.</param>
/// <param name="ItemName">Display name of the item.</param>
/// <param name="Observations">Observations ordered by <see cref="PriceObservation.ObservedAt"/>.</param>
/// <param name="IsFixture">True when the series is synthetic.</param>
/// <param name="SourceLabel">Where the observations come from, for display.</param>
public record PriceHistory(PriceSeriesKey Key, string ItemName, IReadOnlyList<PriceObservation> Observations, bool IsFixture, string SourceLabel);

/// <summary>
/// The only way forecasting reads prices. Forecasting owns this contract so it does not depend on the Market module;
/// Market supplies an adapter over its own history (see ADR 0070).
/// </summary>
public interface IPriceHistorySource
{
    /// <summary>
    /// Lists the series that can be forecast.
    /// </summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The available series.</returns>
    Task<IReadOnlyList<PriceSeriesDescriptor>> ListSeries(CancellationToken cancellationToken);

    /// <summary>Streams series in the source's paging order, without reading all histories up front.</summary>
    IAsyncEnumerable<PriceSeriesDescriptor> BrowseSeries(CancellationToken cancellationToken);

    /// <summary>
    /// Gets observations with <paramref name="from"/> &lt;= observed-at &lt;= <paramref name="until"/>.
    /// The source never returns an observation later than <paramref name="until"/> and may return a shorter
    /// window when retention has removed older data.
    /// </summary>
    /// <param name="key">The series.</param>
    /// <param name="from">Start of the window.</param>
    /// <param name="until">End of the window.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The history, or null when the source does not know the series.</returns>
    Task<PriceHistory?> GetHistory(PriceSeriesKey key, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken);
}
