namespace ForeverAtlas.Market.Deals.Setting;

public record BelowTypicalPercent(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator BelowTypicalPercent(int value) => new(value);
}
