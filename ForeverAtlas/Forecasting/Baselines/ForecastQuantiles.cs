namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>
/// A forecast range in copper: the 10th, 50th and 90th percentile. Roughly 8 in 10 outcomes should fall inside when calibrated.
/// </summary>
public record ForecastQuantiles(long Q10, long Q50, long Q90);
