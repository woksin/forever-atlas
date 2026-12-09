namespace ForeverAtlas.Market.Opportunities.Features;

/// <summary>Observed competing cheap-depth additions and deterministic scenario bounds, never a sale probability.</summary>
internal static class RefillModelV1
{
    internal static decimal? Estimate(IReadOnlyList<FeatureBook> history, decimal band, FeatureParameters parameters)
    {
        var coveredHours = 0m;
        var added = 0m;
        for (var index = 1; index < history.Count; index++)
        {
            var previous = history[index - 1];
            var current = history[index];
            if (!current.IsConsecutiveWith(previous, parameters) || !previous.CanMeasureCompetition || !current.CanMeasureCompetition)
                continue;
            coveredHours += (current.At - previous.At).Ticks / (decimal)TimeSpan.TicksPerHour;
            added += NetCompetingAdditions(previous, current, band);
        }
        return coveredHours > 0 ? added / coveredHours : null;
    }

    internal static long? SellableUnits(long positionUnits, decimal? eligibleDemand, decimal? ahead, decimal? refill, int shareBasisPoints)
    {
        if (positionUnits < 0 || eligibleDemand is null or < 0 || ahead is null or < 0 || refill is null or < 0 ||
            shareBasisPoints is < 0 or > 10_000)
            return null;
        var residual = Math.Max(0, Math.Max(0, eligibleDemand.Value - ahead.Value) - refill.Value);
        var share = shareBasisPoints / 10_000m;
        return (long)Math.Min(positionUnits, decimal.Floor(residual * share));
    }

    static long NetCompetingAdditions(FeatureBook previous, FeatureBook current, decimal band)
    {
        static IEnumerable<FeatureDepth> Competitors(FeatureBook book, decimal ceiling) =>
            book.Rows.TakeWhile(row => row.UnitCopper <= ceiling).Where(row => row.IsOwned == false);

        var now = Competitors(current, band).ToArray();
        var netAdded = Math.Max(0, now.Sum(row => row.Units) - Competitors(previous, band).Sum(row => row.Units));
        if (netAdded == 0 || current.Observation.ExecutionMode != LotExecutionMode.WholeLotOnly)
            return netAdded;

        // A retained listing moving into the band is repricing, not new supply. Unidentified lots cannot be matched.
        var previousIds = previous.Rows.Select(row => row.LotId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return Math.Min(netAdded, now.Where(row => row.LotId is not { } id || !previousIds.Contains(id)).Sum(row => row.Units));
    }
}
