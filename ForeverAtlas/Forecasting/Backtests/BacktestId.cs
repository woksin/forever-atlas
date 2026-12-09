namespace ForeverAtlas.Forecasting.Backtests;

public record BacktestId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<BacktestId>
{
    public static readonly BacktestId NotSet = new(Guid.Empty);

    public static BacktestId New() => new(Guid.NewGuid());

    public static implicit operator BacktestId(Guid value) => new(value);
}
