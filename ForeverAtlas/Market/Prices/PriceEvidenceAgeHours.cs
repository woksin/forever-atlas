namespace ForeverAtlas.Market.Prices;

public record PriceEvidenceAgeHours(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator PriceEvidenceAgeHours(int value) => new(value);
}
