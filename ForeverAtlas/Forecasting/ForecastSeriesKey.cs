namespace ForeverAtlas.Forecasting;

/// <summary>
/// Identifies the market scope of a forecast series, including its provider and evidence scope where applicable.
/// </summary>
public record ForecastSeriesKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator ForecastSeriesKey(string value) => new(value);
}
