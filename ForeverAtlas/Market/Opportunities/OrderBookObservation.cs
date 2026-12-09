namespace ForeverAtlas.Market.Opportunities;

internal enum BookCoverage { Unknown, SummaryOnly, Partial, Complete }

internal enum LotExecutionMode { Unknown, DivisibleUnits, WholeLotOnly }

internal sealed record PriceLevel(long UnitCopper, long Quantity, int? ListingCount = null);

internal sealed record AuctionLot(string? Id, MarketItemId Item, int Quantity, long? TotalBuyoutCopper, bool? IsOwnedByPlayer)
{
    internal UnitAsk Ask => new(TotalBuyoutCopper!.Value, Quantity);
}

/// <summary>Exact unit price: keep lot totals intact even when the per-unit price is fractional.</summary>
internal readonly record struct UnitAsk(long TotalCopper, long Units) : IComparable<UnitAsk>
{
    public int CompareTo(UnitAsk other) =>
        checked((Int128)TotalCopper * other.Units).CompareTo(checked((Int128)other.TotalCopper * Units));
}

internal sealed record BookEvidence(ProviderId Source, string SnapshotId, string GameBuild, DateTimeOffset ObservedAt,
    DateTimeOffset RetrievedAt, DateTimeOffset ValidUntil);

/// <summary>Validated, immutable buyout depth; no missing data is represented as a complete empty book.</summary>
internal sealed class OrderBookObservation
{
    internal const int MaxRows = 500;
    internal const int MaxLotQuantity = 1_000;
    const long MaxSummaryUnitCopper = 100_000_000_000; // 10,000,000 gold

    internal MarketKey Market { get; }
    internal MarketItemId Item { get; }
    internal BookEvidence Evidence { get; }
    internal BookCoverage Coverage { get; }
    internal LotExecutionMode ExecutionMode { get; }
    internal bool DivisibleOwnershipVerified { get; }
    internal long? SummaryLowestUnitCopper { get; }
    internal long? SummaryMedianUnitCopper { get; }
    internal long? SummaryQuantity { get; }
    internal IReadOnlyList<PriceLevel> Levels { get; }
    internal IReadOnlyList<AuctionLot> Buyouts { get; }
    internal IReadOnlyList<AuctionLot> BidOnly { get; }

    OrderBookObservation(RawOrderBook book, PriceLevel[] levels, AuctionLot[] lots)
    {
        Market = book.Market;
        Item = book.Item;
        Evidence = book.Evidence;
        Coverage = book.Coverage;
        ExecutionMode = book.ExecutionMode;
        DivisibleOwnershipVerified = book.DivisibleOwnershipVerified;
        SummaryLowestUnitCopper = book.SummaryLowestUnitCopper;
        SummaryMedianUnitCopper = book.SummaryMedianUnitCopper;
        SummaryQuantity = book.SummaryQuantity;
        Levels = Array.AsReadOnly(levels.OrderBy(level => level.UnitCopper).ToArray());
        Buyouts = Array.AsReadOnly(lots.Where(lot => lot.TotalBuyoutCopper.HasValue).OrderBy(lot => lot.Ask)
            .ThenBy(lot => lot.Id, StringComparer.Ordinal).ThenBy(lot => lot.Quantity).ToArray());
        BidOnly = Array.AsReadOnly(lots.Where(lot => !lot.TotalBuyoutCopper.HasValue).ToArray());
    }

    /// <summary>Reject malformed or mismatched evidence; do not silently drop bad rows and report a complete book.</summary>
    internal static OrderBookObservation Normalize(RawOrderBook book, MarketKey expectedMarket, MarketItemId expectedItem)
    {
        if (book.Market == MarketKey.NotSet || book.Item == MarketItemId.NotSet || book.Market != expectedMarket || book.Item != expectedItem ||
            (!book.IdentityAndTradabilityVerified && book.Coverage != BookCoverage.SummaryOnly) ||
            !Enum.IsDefined(book.Coverage) || !Enum.IsDefined(book.ExecutionMode) ||
            string.IsNullOrWhiteSpace(book.Evidence.Source.Value) || string.IsNullOrWhiteSpace(book.Evidence.GameBuild) ||
            string.IsNullOrWhiteSpace(book.Evidence.SnapshotId) || book.Evidence.RetrievedAt < book.Evidence.ObservedAt ||
            book.Evidence.ValidUntil <= book.Evidence.ObservedAt)
            throw new ArgumentException("Invalid book identity or evidence.", nameof(book));

        if (book.Levels?.Count > MaxRows || book.Lots?.Count > MaxRows || !HasCoherentDepth(book) || !HasCoherentSummary(book))
            throw new ArgumentException("Unsupported book shape.", nameof(book));

        PriceLevel[] levels = book.Levels?.ToArray() ?? [];
        AuctionLot[] lots = book.Lots?.ToArray() ?? [];
        ValidateLevels(levels);
        ValidateLots(lots, expectedItem);
        return new(book, levels, lots);
    }

    static bool HasCoherentDepth(RawOrderBook book) => book.ExecutionMode switch
    {
        LotExecutionMode.DivisibleUnits => book.Lots is null && (book.Levels is not null || book.Coverage != BookCoverage.Complete),
        LotExecutionMode.WholeLotOnly => book.Levels is null && (book.Lots is not null || book.Coverage != BookCoverage.Complete),
        _ => book.Coverage != BookCoverage.Complete
    };

    static bool HasCoherentSummary(RawOrderBook book)
    {
        if (book.Coverage != BookCoverage.SummaryOnly)
            return book.SummaryLowestUnitCopper is null && book.SummaryMedianUnitCopper is null && book.SummaryQuantity is null;

        // A summary is a research quote about a canonical item, not verified tradability or quantity at a price.
        return book.ExecutionMode == LotExecutionMode.Unknown && !book.DivisibleOwnershipVerified &&
            book.Levels is not { Count: > 0 } && book.Lots is not { Count: > 0 } &&
            HasValidSummaryAsks(book) && book.SummaryQuantity is not <= 0;
    }

    static bool HasValidSummaryAsks(RawOrderBook book) =>
        book.SummaryLowestUnitCopper is > 0 and <= MaxSummaryUnitCopper &&
        book.SummaryMedianUnitCopper is null or (> 0 and <= MaxSummaryUnitCopper) &&
        !(book.SummaryMedianUnitCopper < book.SummaryLowestUnitCopper);

    static void ValidateLevels(PriceLevel[] levels)
    {
        var prices = new HashSet<long>();
        foreach (var level in levels)
            if (level is null || level.UnitCopper <= 0 || level.Quantity <= 0 || level.ListingCount is <= 0 ||
                level.ListingCount > level.Quantity || !prices.Add(level.UnitCopper))
                throw new ArgumentException("Invalid or duplicate price level.", nameof(levels));

        _ = levels.Sum(level => checked(level.UnitCopper * level.Quantity));
        _ = levels.Sum(level => level.Quantity);
    }

    static void ValidateLots(AuctionLot[] lots, MarketItemId item)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lot in lots)
            if (lot is null || lot.Item != item || lot.Quantity is <= 0 or > MaxLotQuantity || lot.TotalBuyoutCopper is <= 0 ||
                (lot.Id is not null && (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id))))
                throw new ArgumentException("Invalid, mismatched or duplicate auction lot.", nameof(lots));

        _ = lots.Sum(lot => lot.TotalBuyoutCopper ?? 0L);
    }
}

/// <summary>Adapter input. Divisible depth must be explicitly executable and already verified as non-owned.</summary>
internal sealed record RawOrderBook(MarketKey Market, MarketItemId Item, BookEvidence Evidence, BookCoverage Coverage,
    LotExecutionMode ExecutionMode, bool IdentityAndTradabilityVerified, IReadOnlyList<PriceLevel>? Levels,
    IReadOnlyList<AuctionLot>? Lots, bool DivisibleOwnershipVerified = false,
    long? SummaryLowestUnitCopper = null, long? SummaryMedianUnitCopper = null, long? SummaryQuantity = null)
{
    internal OrderBookObservation Normalize() => OrderBookObservation.Normalize(this, Market, Item);
}
