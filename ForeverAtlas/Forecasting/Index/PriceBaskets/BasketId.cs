namespace ForeverAtlas.Forecasting.Index.PriceBaskets;

public record BasketId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<BasketId>
{
    public static readonly BasketId NotSet = new(Guid.Empty);

    public static BasketId New() => new(Guid.NewGuid());

    public static implicit operator BasketId(Guid value) => new(value);
}
