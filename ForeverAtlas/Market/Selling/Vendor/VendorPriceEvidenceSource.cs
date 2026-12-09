namespace ForeverAtlas.Market.Selling.Vendor;

public record VendorPriceEvidenceSource(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator VendorPriceEvidenceSource(string value) => new(value);
}
