using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Workshop.Production.Plan;

namespace ForeverAtlas.Market.Opportunities.Crafting;

/// <summary>One current order book per item. Workshop's purchase requirements are used, never its summary prices.</summary>
internal sealed class CraftPricing(IBookHistory history, CraftMarket market, DateTimeOffset asOf, bool demo)
{
    static readonly TimeSpan _lookback = TimeSpan.FromDays(7);
    readonly Dictionary<int, OrderBookObservation?> _books = [];

    internal async Task<CraftOption> Buy(CraftAlternativeRequest request, CancellationToken cancellationToken)
    {
        var line = await Walk(request.ItemId, request.Units, cancellationToken);
        var comparison = line.CashCopper is { } cash
            ? CraftOption.Value(line.PurchasedUnits, new(cash), request.TermsFor(line.PurchasedUnits))
            : new(line.PurchaseStatus, Reason: line.PurchaseReason);
        return comparison with { Materials = [line] };
    }

    internal async Task<CraftMaterial[]> Materials(IEnumerable<ShoppingLine> shopping, IReadOnlyDictionary<int, long> owned,
        CraftPlayerInputs inputs, CancellationToken cancellationToken)
    {
        var required = shopping.ToDictionary(line => line.ItemId, line => line.Quantity);
        var lines = new List<CraftMaterial>();
        foreach (var item in required.Keys.Union(owned.Keys).Order())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var missing = required.GetValueOrDefault(item);
            var consumed = owned.GetValueOrDefault(item);
            var netAlternative = inputs.FreeStock.GetValueOrDefault(item)?.NetAlternativeUnitCopper;
            var line = await BuyMaterial(item, missing, inputs.VendorSupply.GetValueOrDefault(item), cancellationToken);
            lines.Add(line with
            {
                OwnedUnits = consumed,
                OpportunityCopper = consumed == 0 ? 0 : netAlternative is >= 0 ? checked(consumed * netAlternative.Value) : null
            });
        }
        return [.. lines];
    }

    async Task<CraftMaterial> BuyMaterial(int itemId, long quantity, VerifiedVendorSupply? vendor, CancellationToken cancellationToken)
    {
        if (quantity == 0)
            return new(itemId, 0, 0, 0, 0, 0, OpportunityStatus.NotApplicable, OpportunityReason.None, null, []);
        var auction = await Walk(itemId, quantity, cancellationToken);
        if (vendor is not { UnitCopper: >= 0 } || vendor.Units < quantity) return auction;
        var vendorCost = checked(quantity * vendor.UnitCopper);
        return auction.CashCopper is { } cash && cash <= vendorCost ? auction :
            new(itemId, 0, quantity, quantity, vendorCost, 0, OpportunityStatus.Available, OpportunityReason.None, null, [], FromVendor: true);
    }

    async Task<CraftMaterial> Walk(int itemId, long quantity, CancellationToken cancellationToken)
    {
        if (quantity > AcquisitionWalker.MaxRequestedUnits) return Missing(OpportunityStatus.Unknown, OpportunityReason.OutOfRange);
        var book = await CurrentBook(itemId, cancellationToken);
        if (book is null) return Missing(OpportunityStatus.Unknown, OpportunityReason.BookUnavailable);
        var walk = AcquisitionWalker.Walk(book, AcquisitionStrategy.FixedQuantity, (int)quantity, asOf);
        if (walk.Fill is not { UnfilledUnits: 0 } fill)
            return Missing(walk.Fill is null ? walk.Status : OpportunityStatus.Unknown,
                walk.Fill is null ? walk.Reason : OpportunityReason.InsufficientDepth, book.Evidence);
        return new(itemId, 0, quantity, fill.Units, fill.CostCopper, 0, walk.Status, walk.Reason, book.Evidence,
            [.. fill.Lots.Select(lot => lot.Id).OfType<string>()]);

        CraftMaterial Missing(OpportunityStatus status, OpportunityReason reason, BookEvidence? evidence = null) =>
            new(itemId, 0, quantity, 0, null, 0, status, reason, evidence, []);
    }

    async Task<OrderBookObservation?> CurrentBook(int itemId, CancellationToken cancellationToken)
    {
        if (_books.TryGetValue(itemId, out var cached)) return cached;
        var item = MarketItemId.For(market.Key, itemId);
        var books = await history.ForItem(market.Workspace, market.Key, item, asOf - _lookback, cancellationToken);
        var current = books.LastOrDefault(book => book.Market == market.Key && book.Item == item &&
            book.Evidence.GameBuild == market.GameBuild && book.Evidence.ObservedAt >= asOf - _lookback &&
            book.Evidence.RetrievedAt <= asOf && Allows(book));
        return _books[itemId] = current;
    }

    bool Allows(OrderBookObservation book)
    {
        var source = book.Evidence.Source;
        if (!demo && source.Value is FixtureMarketProvider.Id or "market-reset-fixture") return false;
        var capability = book.Coverage == BookCoverage.SummaryOnly ? SourceCapabilities.ItemSummary : book.ExecutionMode switch
        {
            LotExecutionMode.DivisibleUnits => SourceCapabilities.AggregateDepth,
            LotExecutionMode.WholeLotOnly => SourceCapabilities.ExecutableLots,
            _ => SourceCapabilities.ItemSummary
        };
        return SourceRights.CanPersist(source, capability);
    }
}
