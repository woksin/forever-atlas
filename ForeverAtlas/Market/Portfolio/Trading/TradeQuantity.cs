namespace ForeverAtlas.Market.Portfolio.Trading;

public record TradeQuantity(long Value) : ConceptAs<long>(Value)
{
    public static implicit operator TradeQuantity(long value) => new(value);
}
