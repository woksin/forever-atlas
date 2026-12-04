namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>
/// Something that lowers confidence in a forecast. Each reason present takes confidence down one step.
/// </summary>
public enum ConfidenceReason
{
    /// <summary>The latest observation is more than two hours older than the cutoff.</summary>
    AgingObservation,

    /// <summary>More than a fifth of the observations in the data window had no price.</summary>
    MissingObservations,

    /// <summary>Fewer than a hundred horizon-length price changes back the range.</summary>
    ShortHistory,

    /// <summary>A verified content change touching the item took effect in the last seven days or will within the horizon.</summary>
    ContentChangeNearby
}
