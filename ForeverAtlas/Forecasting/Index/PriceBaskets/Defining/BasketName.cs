namespace ForeverAtlas.Forecasting.Index.PriceBaskets.Defining;

public record BasketName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator BasketName(string value) => new(value);
}
