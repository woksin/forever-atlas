namespace ForeverAtlas.Market.Prices;

public static class PriceSeries
{
    /// <summary>
    /// Merges observations into an existing series by observation instant. Replaying the same retrieval changes nothing,
    /// and a late retrieval of older observations lands in order.
    /// </summary>
    public static T[] Merge<T>(IEnumerable<T> existing, IEnumerable<T> incoming, Func<T, DateTimeOffset> observedAt)
    {
        var byInstant = new SortedDictionary<DateTimeOffset, T>();
        foreach (var point in existing.Concat(incoming))
        {
            byInstant[observedAt(point)] = point;
        }

        return [.. byInstant.Values];
    }
}
