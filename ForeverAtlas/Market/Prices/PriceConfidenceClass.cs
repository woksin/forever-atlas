using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Market.Prices;

public record PriceConfidenceClass(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator PriceConfidenceClass?(string? value) => value is null ? null : new(value);
}
