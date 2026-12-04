namespace ForeverAtlas.Forecasting;

/// <summary>
/// Identifies the market a price series belongs to (for example one realm and faction). Opaque to forecasting.
/// </summary>
public record MarketKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator MarketKey(string value) => new(value);
}
