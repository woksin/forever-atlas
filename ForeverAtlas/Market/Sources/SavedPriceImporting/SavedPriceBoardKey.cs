namespace ForeverAtlas.Market.Sources.SavedPriceImporting;

public record SavedPriceBoardKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator SavedPriceBoardKey(string value) => new(value);
}
