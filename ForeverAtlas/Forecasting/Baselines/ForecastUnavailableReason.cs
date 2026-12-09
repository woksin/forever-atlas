namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>
/// Why no forecast is given. A missing forecast is always explained; it is never replaced by a guess.
/// </summary>
public enum ForecastUnavailableReason
{
    None,
    NoObservations,
    InsufficientHistory,
    StaleData
}
