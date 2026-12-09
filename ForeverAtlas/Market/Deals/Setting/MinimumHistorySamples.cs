namespace ForeverAtlas.Market.Deals.Setting;

public record MinimumHistorySamples(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator MinimumHistorySamples(int value) => new(value);
}
