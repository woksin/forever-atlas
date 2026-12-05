namespace ForeverAtlas.Forecasting.Index.PriceBaskets;

/// <summary>
/// What an index point does when an item of the basket has no usable asking price on that day.
/// A missing price is never counted as zero under either policy.
/// </summary>
public enum MissingDataPolicy
{
    /// <summary>
    /// Leave the item out of the point and renormalise the weights of the items that remain.
    /// The point is suppressed when they carry less than <see cref="InflationIndexCalculator.MinimumCoverage"/> of the basket weight.
    /// </summary>
    ExcludeAndRenormalise,

    /// <summary>
    /// Publish a point only when every item of the basket has a usable price that day.
    /// </summary>
    SuppressPoint
}
