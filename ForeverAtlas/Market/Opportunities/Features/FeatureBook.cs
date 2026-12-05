namespace ForeverAtlas.Market.Opportunities.Features;

/// <summary>The sorted buyout side of a validated book, shared by feature calculations. Bid-only lots never enter depth.</summary>
internal sealed class FeatureBook(OrderBookObservation observation)
{
    internal OrderBookObservation Observation { get; } = observation;
    internal DateTimeOffset At => Observation.Evidence.ObservedAt;
    internal bool IsComplete => Observation.Coverage == BookCoverage.Complete;
    internal bool CanMeasureCompetition => IsComplete && (Observation.ExecutionMode switch
    {
        LotExecutionMode.DivisibleUnits => Observation.DivisibleOwnershipVerified,
        LotExecutionMode.WholeLotOnly => Rows.All(row => row.IsOwned.HasValue),
        _ => false
    });

    internal IReadOnlyList<FeatureDepth> Rows { get; } = observation.Coverage is BookCoverage.Complete or BookCoverage.Partial
        ? Array.AsReadOnly((observation.ExecutionMode switch
        {
            LotExecutionMode.DivisibleUnits => observation.Levels.Select(level => new FeatureDepth(level.UnitCopper,
                level.Quantity, null, observation.DivisibleOwnershipVerified ? false : null)),
            LotExecutionMode.WholeLotOnly => observation.Buyouts.Select(lot => new FeatureDepth(
                (decimal)lot.TotalBuyoutCopper!.Value / lot.Quantity, lot.Quantity, lot.Id, lot.IsOwnedByPlayer)),
            _ => Enumerable.Empty<FeatureDepth>()
        }).ToArray()) : [];

    internal bool IsSummary => Observation.Coverage == BookCoverage.SummaryOnly;
    internal BookSummary Summary => IsSummary ? ReadSummary(Observation) : default;
    internal decimal? Ask => Rows.Count > 0 ? Rows[0].UnitCopper : Summary.Lowest;

    // M2a owns the normalized summary fields. Until that adapter lands, a summary has no price, not zero depth.
    // Wire this to the M2a summary fields at integration; never fall back to manufacturing a level.
    static BookSummary ReadSummary(OrderBookObservation observation) => default;

    internal long TotalDepth => Rows.Sum(row => row.Units);
    internal long DepthBelow(decimal band) => Rows.TakeWhile(row => row.UnitCopper <= band).Sum(row => row.Units);

    internal bool SameSeries(FeatureBook other) => Observation.Market == other.Observation.Market && Observation.Item == other.Observation.Item &&
        Observation.Evidence.Source == other.Observation.Evidence.Source && Observation.Evidence.GameBuild == other.Observation.Evidence.GameBuild &&
        Observation.ExecutionMode == other.Observation.ExecutionMode;

    internal bool IsConsecutiveWith(FeatureBook previous, FeatureParameters parameters) =>
        IsComplete && previous.IsComplete && SameSeries(previous) && At > previous.At && At - previous.At <= TimeSpan.FromHours(parameters.MaximumGapHours);
}

internal readonly record struct FeatureDepth(decimal UnitCopper, long Units, string? LotId, bool? IsOwned);

internal readonly record struct BookSummary(long? Lowest, long? Median);
