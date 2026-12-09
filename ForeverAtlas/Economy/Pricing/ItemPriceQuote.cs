namespace ForeverAtlas.Economy.Pricing;

public record ItemPriceQuote(int ItemId, long? AskCopper, long? ReferenceCopper, long? AvailableQuantity, DateTimeOffset? ObservedAt, string Source, bool IsFixture)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
    public string? ReferenceBasis { get; init; }
    public string? SourceEvidence { get; init; }
}
