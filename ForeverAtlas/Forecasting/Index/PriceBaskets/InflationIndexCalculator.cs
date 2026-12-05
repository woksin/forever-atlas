using ForeverAtlas.Forecasting.Baselines;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets;

/// <summary>
/// How one item contributed to a computed index.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="HistoryFound">False when the price source does not know the item in this market.</param>
/// <param name="BasePriceCopper">Median asking price in the base period, or null when it had no usable price.</param>
/// <param name="BaseObservations">Usable prices in the base period.</param>
public record BasketItemBasis(PriceItemKey Item, bool HistoryFound, long? BasePriceCopper, int BaseObservations);

/// <summary>
/// One day of the index. A null value means the point is suppressed by the policy; it is never shown as zero.
/// </summary>
/// <param name="Day">Start of the UTC day.</param>
/// <param name="Value">The index, where the base period is 100, or null when suppressed.</param>
/// <param name="Coverage">Share of the basket weight that had a usable price and a base price, from 0 to 1.</param>
/// <param name="ItemsIncluded">Items that contributed.</param>
/// <param name="ItemsTotal">Items in the basket.</param>
/// <param name="MissingItems">Items without a usable price that day or without a base price.</param>
public record IndexPoint(
    DateTimeOffset Day,
    double? Value,
    double Coverage,
    int ItemsIncluded,
    int ItemsTotal,
    IEnumerable<PriceItemKey> MissingItems)
{
    public long? FullBasketCopper { get; init; }
}

/// <summary>
/// Fixed-basket price index of asking prices. For each day the price relative of an item is its daily median ask divided by its
/// median ask in the base period; the index is 100 times the weighted mean of the relatives. Missing prices are
/// handled only by the basket's <see cref="MissingDataPolicy"/>.
/// </summary>
public static class InflationIndexCalculator
{
    public const double BaseValue = 100;

    /// <summary>
    /// Least share of basket weight that must contribute for <see cref="MissingDataPolicy.ExcludeAndRenormalise"/> to publish a point.
    /// </summary>
    public const double MinimumCoverage = 0.5;

    public const int MaxPoints = 90;

    static readonly TimeSpan _day = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets the end of the window the index reads, bounded so one query reads a bounded number of days.
    /// </summary>
    /// <param name="basePeriodEnd">End of the base period.</param>
    /// <param name="now">The current instant.</param>
    /// <returns>The last instant read.</returns>
    public static DateTimeOffset WindowEnd(DateTimeOffset basePeriodEnd, DateTimeOffset now)
    {
        var limit = FirstDay(basePeriodEnd) + (_day * MaxPoints);
        return now < limit ? now : limit;
    }

    /// <summary>
    /// Computes the bases and daily points.
    /// </summary>
    /// <param name="items">The basket items with weights.</param>
    /// <param name="basePeriodStart">Start of the base period.</param>
    /// <param name="basePeriodEnd">End of the base period.</param>
    /// <param name="policy">The missing-data policy.</param>
    /// <param name="observations">Observations per item; null when the source does not know the item.</param>
    /// <param name="until">The last instant read, see <see cref="WindowEnd"/>.</param>
    /// <returns>The basis of each item and the points, oldest first.</returns>
    public static (IReadOnlyList<BasketItemBasis> Bases, IReadOnlyList<IndexPoint> Points) Compute(
        IReadOnlyList<BasketItem> items,
        DateTimeOffset basePeriodStart,
        DateTimeOffset basePeriodEnd,
        MissingDataPolicy policy,
        IReadOnlyDictionary<PriceItemKey, IReadOnlyList<PriceObservation>?> observations,
        DateTimeOffset until)
    {
        var usable = items.ToDictionary(
            item => item.Item,
            item => (IReadOnlyList<PriceObservation>)[.. (observations.GetValueOrDefault(item.Item) ?? []).Where(observation => observation.PriceCopper is > 0)]);

        var baseMedians = new Dictionary<PriceItemKey, double>();
        var bases = items.Select(item =>
        {
            var prices = usable[item.Item].Where(observation => observation.ObservedAt >= basePeriodStart && observation.ObservedAt <= basePeriodEnd).ToArray();
            if (prices.Length > 0) baseMedians[item.Item] = Median(prices);
            return new BasketItemBasis(
                item.Item,
                observations.GetValueOrDefault(item.Item) is not null,
                prices.Length == 0 ? null : (long)Math.Round(baseMedians[item.Item]),
                prices.Length);
        }).ToArray();

        var totalWeight = items.Sum(item => item.Weight);
        var wholeItems = items.All(item => item.Weight == Math.Truncate(item.Weight));
        var points = new List<IndexPoint>();
        for (var day = FirstDay(basePeriodEnd); day <= until && points.Count < MaxPoints; day += _day)
        {
            var included = new List<(BasketItem Item, double Relative, double Median)>();
            var missing = new List<PriceItemKey>();
            foreach (var item in items)
            {
                var today = usable[item.Item].Where(observation => observation.ObservedAt >= day && observation.ObservedAt < day + _day).ToArray();
                if (!baseMedians.TryGetValue(item.Item, out var basePrice) || today.Length == 0)
                {
                    missing.Add(item.Item);
                    continue;
                }

                var median = Median(today);
                included.Add((item, median / basePrice, median));
            }

            var includedWeight = included.Sum(entry => entry.Item.Weight);
            var coverage = totalWeight == 0 ? 0 : (double)(includedWeight / totalWeight);
            var publish = included.Count > 0 && (policy == MissingDataPolicy.SuppressPoint ? missing.Count == 0 : coverage >= MinimumCoverage);
            double? value = publish ? BaseValue * included.Sum(entry => (double)entry.Item.Weight * entry.Relative) / (double)includedWeight : null;
            var fullCost = missing.Count == 0 && wholeItems ? included.Sum(entry => (double)entry.Item.Weight * entry.Median) : 0;
            points.Add(new(day, value, coverage, included.Count, items.Count, missing)
            {
                FullBasketCopper = fullCost is >= 1 and <= 9_007_199_254_740_991d ? (long)Math.Round(fullCost) : null
            });
        }

        return (bases, points);
    }

    static DateTimeOffset FirstDay(DateTimeOffset basePeriodEnd) =>
        new DateTimeOffset(basePeriodEnd.UtcDateTime.Date, TimeSpan.Zero) + _day;

    static double Median(IEnumerable<PriceObservation> observations) =>
        Statistics.Median(observations.Select(observation => (double)observation.PriceCopper!.Value));
}
