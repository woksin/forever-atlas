using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Market.Selling.Assumptions;

public record AuctionDepositModel(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator AuctionDepositModel?(string? value) => value is null ? null : new(value);
}
