using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Market.Portfolio.Trading;

public record TradeNote(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator TradeNote?(string? value) => value is null ? null : new(value);
}
