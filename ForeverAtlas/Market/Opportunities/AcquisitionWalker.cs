namespace ForeverAtlas.Market.Opportunities;

internal sealed record AcquisitionFill(long Units, long CostCopper, long UnfilledUnits, long ExcessUnits,
    UnitAsk MarginalAsk, UnitAsk? NextAsk, IReadOnlyList<AuctionLot> Lots)
{
    internal UnitAsk Average => new(CostCopper, Units);
    internal decimal? GapPercent => NextAsk is { } next
        ? checked((decimal)((Int128)next.TotalCopper * MarginalAsk.Units - (Int128)MarginalAsk.TotalCopper * next.Units) /
            (decimal)((Int128)MarginalAsk.TotalCopper * next.Units) * 100m)
        : null;
}

internal sealed record AcquisitionResult(OpportunityStatus Status, OpportunityReason Reason, AcquisitionFill? Fill = null);

internal static class AcquisitionWalker
{
    internal const int MaxRequestedUnits = 1_000;
    internal const int MaxPrefixTiers = OrderBookObservation.MaxRows;

    internal static AcquisitionResult Walk(OrderBookObservation book, AcquisitionStrategy strategy, int amount, DateTimeOffset asOf)
    {
        if (asOf < book.Evidence.RetrievedAt || asOf >= book.Evidence.ValidUntil)
            return new(OpportunityStatus.Stale, OpportunityReason.ExpiredEvidence);
        if (book.Coverage != BookCoverage.Complete || book.ExecutionMode == LotExecutionMode.Unknown)
            return new(OpportunityStatus.Unknown, OpportunityReason.DepthUnavailable);
        if ((book.ExecutionMode == LotExecutionMode.DivisibleUnits && !book.DivisibleOwnershipVerified) ||
            book.Buyouts.Any(lot => !lot.IsOwnedByPlayer.HasValue))
            return new(OpportunityStatus.Blocked, OpportunityReason.OwnershipUnverified);

        return strategy switch
        {
            AcquisitionStrategy.PriceGapScenario when amount is > 0 and <= MaxPrefixTiers => Prefix(book, amount),
            AcquisitionStrategy.FixedQuantity when amount is > 0 and <= MaxRequestedUnits => Cover(book, amount),
            _ => new(OpportunityStatus.Blocked, OpportunityReason.InvalidInputs)
        };
    }

    static AcquisitionResult Prefix(OrderBookObservation book, int tiers)
    {
        // No counterfactual floor claim if own auctions would be left behind.
        if (book.Buyouts.Any(lot => lot.IsOwnedByPlayer is true))
            return new(OpportunityStatus.Blocked, OpportunityReason.OwnLotsInBook);
        var rows = Rows(book).ToArray();
        var index = 0;
        for (var tier = 0; tier < tiers; tier++)
        {
            if (index == rows.Length)
                return new(OpportunityStatus.Unknown, OpportunityReason.InsufficientDepth);
            var ask = rows[index++].Ask;
            while (index < rows.Length && ask.CompareTo(rows[index].Ask) == 0)
                index++;
        }
        return Filled(rows[..index], 0, 0, index < rows.Length ? rows[index].Ask : null);
    }

    static AcquisitionResult Cover(OrderBookObservation book, int requested)
    {
        var rows = Rows(book).ToArray();
        var available = rows.Sum(row => row.Units);
        if (available < requested)
            return available == 0 ? new(OpportunityStatus.Unknown, OpportunityReason.InsufficientDepth) :
                Filled(rows, requested - available, 0);
        if (book.ExecutionMode == LotExecutionMode.WholeLotOnly)
        {
            var lots = MinimumCostCover(rows, requested);
            return Filled(lots, 0, lots.Sum(row => row.Units) - requested);
        }

        var consumed = new List<BookRow>();
        var remaining = (long)requested;
        foreach (var row in rows)
        {
            if (remaining == 0) break;
            var units = Math.Min(remaining, row.Units);
            consumed.Add(row with { Units = units, Cost = checked(row.Ask.TotalCopper * units) });
            remaining -= units;
        }
        return Filled(consumed, 0, 0);
    }

    static BookRow[] MinimumCostCover(BookRow[] rows, int requested)
    {
        // 0/1 cover with a saturated terminal bucket. Descending iteration cannot spend a lot twice.
        var best = new CoverChoice?[requested + 1];
        best[0] = new(0, 0, null, null);
        foreach (var row in rows)
        {
            for (var count = requested - 1; count >= 0; count--)
            {
                if (best[count] is not { } previous) continue;
                var units = checked(previous.Units + (int)row.Units);
                var cost = checked(previous.Cost + row.Cost);
                var bucket = Math.Min(units, requested);
                if (best[bucket] is not { } current || cost < current.Cost || (cost == current.Cost && units < current.Units))
                    best[bucket] = new(units, cost, row, previous);
            }
        }
        var chosen = new Stack<BookRow>();
        for (var choice = best[requested]; choice?.Row is { } row; choice = choice.Previous)
            chosen.Push(row);
        return chosen.ToArray();
    }

    static IEnumerable<BookRow> Rows(OrderBookObservation book) => book.ExecutionMode == LotExecutionMode.DivisibleUnits
        ? book.Levels.Select(level => new BookRow(new(level.UnitCopper, 1), level.Quantity, checked(level.UnitCopper * level.Quantity), null))
        : book.Buyouts.Where(lot => lot.IsOwnedByPlayer is false)
            .Select(lot => new BookRow(lot.Ask, lot.Quantity, lot.TotalBuyoutCopper!.Value, lot));

    static AcquisitionResult Filled(IReadOnlyList<BookRow> rows, long unfilled, long excess, UnitAsk? next = null) =>
        new(unfilled == 0 ? OpportunityStatus.Available : OpportunityStatus.Blocked,
            unfilled == 0 ? OpportunityReason.None : OpportunityReason.InsufficientDepth,
            new(rows.Sum(row => row.Units), rows.Sum(row => row.Cost), unfilled, excess, rows[^1].Ask, next,
                rows.Select(row => row.Lot).OfType<AuctionLot>().ToArray()));

    sealed record BookRow(UnitAsk Ask, long Units, long Cost, AuctionLot? Lot);
    sealed record CoverChoice(int Units, long Cost, BookRow? Row, CoverChoice? Previous);
}
