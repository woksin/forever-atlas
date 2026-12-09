namespace ForeverAtlas.Forecasting;

/// <summary>
/// Identifies the item of a price series. It uses the same key as a content subject of kind item,
/// which is how content facts are matched to a series.
/// </summary>
public record PriceItemKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator PriceItemKey(string value) => new(value);
}
