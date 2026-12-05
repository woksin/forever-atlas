using ForeverAtlas.Forecasting;
using ForeverAtlas.Forecasting.Fixture;
using ForeverAtlas.Market.Prices.History;

namespace ForeverAtlas;

/// <summary>
/// Composes stored Market history with the standalone forecast demo. The requested key selects one source for the whole read.
/// </summary>
internal sealed class ForecastPriceHistorySource(MarketPriceHistorySource market, FixturePriceHistorySource fixture) : IPriceHistorySource
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PriceSeriesDescriptor>> ListSeries(CancellationToken cancellationToken) =>
        [.. await market.ListSeries(cancellationToken), .. await fixture.ListSeries(cancellationToken)];

    /// <inheritdoc/>
    public Task<PriceHistory?> GetHistory(PriceSeriesKey key, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken) =>
        key.Market == FixturePriceHistorySource.Market
            ? fixture.GetHistory(key, from, until, cancellationToken)
            : market.GetHistory(key, from, until, cancellationToken);
}
