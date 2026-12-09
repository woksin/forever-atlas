namespace ForeverAtlas.Forecasting;

/// <summary>
/// Forecast horizons; the value is the horizon in hours.
/// </summary>
public enum ForecastHorizon
{
    SixHours = 6,
    OneDay = 24,
    SevenDays = 168,
    ThirtyDays = 720
}

public static class ForecastHorizonExtensions
{
    public static TimeSpan Duration(this ForecastHorizon horizon) => TimeSpan.FromHours((int)horizon);
}
