namespace ForeverAtlas.Market.Portfolio.Trading;

public record TradeItemName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator TradeItemName(string value) => new(value);
}
