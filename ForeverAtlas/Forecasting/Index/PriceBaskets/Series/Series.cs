using ForeverAtlas.Forecasting.Index.PriceBaskets.Listing;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets.Series;

/// <summary>
/// The index of one basket version in one market, with everything needed to judge it: the basket, weights, base period
/// and policy it was built with, the coverage of every point and what the prices are. Computed on read; nothing is stored.
/// </summary>
[ReadModel]
public record InflationIndexSeries(
    BasketId BasketId,
    string Name,
    int Version,
    int LatestVersion,
    ForecastSeriesKey Market,
    IEnumerable<BasketItem> Items,
    DateTimeOffset BasePeriodStart,
    DateTimeOffset BasePeriodEnd,
    MissingDataPolicy Policy,
    double BaseValue,
    double MinimumCoverage,
    bool IsFixture,
    string SourceLabel,
    string PriceBasis,
    DateTimeOffset ComputedAt,
    IEnumerable<BasketItemBasis> ItemBases,
    IEnumerable<IndexPoint> Points)
{
    public const string AskingPricesNotSales = "Lowest listed asking prices, not completed sales.";

    /// <summary>
    /// Gets the index of a basket version in a market.
    /// </summary>
    /// <param name="basketId">The basket.</param>
    /// <param name="market">The market; prices are read only from this market.</param>
    /// <param name="version">The version, or the latest when not given.</param>
    /// <param name="prices">The retained price history.</param>
    /// <param name="readModels">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The series, or null when the basket or version is unknown.</returns>
    public static async Task<InflationIndexSeries?> InflationIndex(
        BasketId basketId,
        ForecastSeriesKey market,
        int? version,
        IPriceHistorySource prices,
        IReadModels readModels,
        TimeProvider clock)
    {
        if (basketId is null || string.IsNullOrWhiteSpace(market?.Value)) return null;

        var basket = basketId == DefaultPriceBasket.Id ? DefaultPriceBasket.BuiltIn :
            await readModels.GetInstanceById<PriceBasket>(basketId.Value);
        var chosen = basket?.Versions.FirstOrDefault(candidate => candidate.Version == (version ?? basket.LatestVersion));
        if (basket is null || chosen is null)
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var items = chosen.Items.ToArray();
        var until = InflationIndexCalculator.WindowEnd(chosen.BasePeriodEnd, now);
        var histories = new Dictionary<PriceItemKey, IReadOnlyList<PriceObservation>?>();
        var fixture = false;
        var labels = new SortedSet<string>();
        foreach (var item in items)
        {
            var history = await prices.GetHistory(new(market, item.Item), chosen.BasePeriodStart, until, CancellationToken.None);
            histories[item.Item] = history?.Observations;
            if (history is not null)
            {
                fixture |= history.IsFixture;
                labels.Add(history.SourceLabel);
            }
        }

        var (bases, points) = InflationIndexCalculator.Compute(items, chosen.BasePeriodStart, chosen.BasePeriodEnd, chosen.Policy, histories, until);
        return new(
            basket.Id,
            basket.Name,
            chosen.Version,
            basket.LatestVersion,
            market,
            items,
            chosen.BasePeriodStart,
            chosen.BasePeriodEnd,
            chosen.Policy,
            InflationIndexCalculator.BaseValue,
            InflationIndexCalculator.MinimumCoverage,
            fixture,
            labels.Count == 0 ? "No price source knows these items in this market" : string.Join("; ", labels),
            AskingPricesNotSales,
            now,
            bases,
            points);
    }
}
