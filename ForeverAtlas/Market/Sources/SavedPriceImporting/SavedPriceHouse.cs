namespace ForeverAtlas.Market.Sources.SavedPriceImporting;

public record SavedPriceHouse(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator SavedPriceHouse(string value) => new(value);
}
