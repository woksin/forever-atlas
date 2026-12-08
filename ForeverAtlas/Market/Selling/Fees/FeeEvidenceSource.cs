namespace ForeverAtlas.Market.Selling.Fees;

public record FeeEvidenceSource(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator FeeEvidenceSource(string value) => new(value);
}
