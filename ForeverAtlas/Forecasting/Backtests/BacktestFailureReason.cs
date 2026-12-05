namespace ForeverAtlas.Forecasting.Backtests;

public enum BacktestFailureReason
{
    /// <summary>The price source knew none of the requested series.</summary>
    NoPriceHistory,

    /// <summary>No cutoff fitted between the start of the period and one horizon before its end.</summary>
    PeriodShorterThanHorizon,

    /// <summary>The requested model versions are no longer available.</summary>
    ModelVersionsUnavailable
}
