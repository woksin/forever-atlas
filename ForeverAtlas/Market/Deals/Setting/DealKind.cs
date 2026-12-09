namespace ForeverAtlas.Market.Deals.Setting;

public record DealKind(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator DealKind(string value) => new(value);
}
