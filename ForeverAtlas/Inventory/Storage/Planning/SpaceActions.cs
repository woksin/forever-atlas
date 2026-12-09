using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Market.Selling.Advisor;

namespace ForeverAtlas.Inventory.Storage.Planning;

sealed class SpaceActions(SpaceDestinations destinations, StockClaimSources claims, IReadOnlyDictionary<int, ItemInfoObservation> catalog,
    IReadOnlyDictionary<int, SellAdvice> sell, IReadOnlySet<int> protectedItems, InventorySection bags)
{
    internal SpaceAction[] Rank(IEnumerable<SpaceStack> stacks) =>
        [.. stacks.GroupBy(stack => stack.Item.ItemId).SelectMany(group => ForItem(group.Key, [.. group]))
            .OrderBy(action => Priority(action.Kind)).ThenByDescending(action => action.Slots).ThenByDescending(action => action.ValueCopper)
            .ThenBy(action => action.ItemId).ThenBy(action => action.ValueSource, StringComparer.Ordinal)];

    IEnumerable<SpaceAction> ForItem(int itemId, SpaceStack[] stacks)
    {
        var item = catalog.GetValueOrDefault(itemId);
        var hints = stacks.Select(stack => (Stack: stack, Hint: CurrentHint(stack))).ToArray();
        var name = item?.Name ?? hints.Select(row => row.Hint).OfType<SellAdvice>().FirstOrDefault()?.ItemName;
        var (quantity, freed) = SpaceStacks.Consolidate(stacks, item?.StackSize);
        if (freed > 0) return [new("consolidate", itemId, name, quantity, freed, null, null, null, null)];

        var itemClaims = claims.ForItem(itemId).ToArray();
        var routed = protectedItems.Contains(itemId);
        var keep = routed || itemClaims.Any(claim => claim.Source != "wanted") || hints.Any(row => row.Hint?.Decision == SellDecision.Keep);
        if (!routed && CanTopUp(itemClaims, hints.Select(row => row.Hint)) && destinations.Needed(itemId, item?.StackSize, stacks, itemClaims.Sum(claim => claim.CountedQuantity)) is { } mail)
            return [ForMove(itemId, name, mail)];

        if (!keep)
        {
            var sales = Sales(itemId, name, item, hints).ToArray();
            if (sales.Length > 0) return sales;
        }
        return destinations.Bank(itemId, stacks, !keep && hints.All(row => row.Hint is not null)) is { } bank
            ? [ForMove(itemId, name, bank)] : [];
    }

    static bool CanTopUp(StockClaim[] claims, IEnumerable<SellAdvice?> hints) =>
        !claims.Any(claim => claim is { Source: "reserve", Quantity: null }) &&
        hints.All(hint => hint is { Protection: { GearSet: null, KeepList: false, RaidPrep: false, QuestNeed: false } });

    SellAdvice? CurrentHint(SpaceStack stack) => sell.GetValueOrDefault(stack.Number) is { } hint &&
        hint.ItemId == stack.Item.ItemId && hint.Quantity == stack.Item.Quantity && hint.StockObservedAt == bags.ObservedAt && hint.StockSource == bags.Source
            ? hint : null;

    static SpaceAction ForMove(int id, string? name, Move move) => new(move.Kind, id, name, move.Quantity, move.Slots,
        move.Destination, null, null, null);

    static IEnumerable<SpaceAction> Sales(int itemId, string? name, ItemInfoObservation? item, IEnumerable<(SpaceStack Stack, SellAdvice? Hint)> rows) =>
        rows.Where(row => row.Hint is not null).Select(row => Sale(row.Stack, row.Hint!, item)).OfType<SaleEvidence>()
            .GroupBy(sale => (sale.Kind, sale.Source, sale.ObservedAt)).Select(group =>
            {
                var value = group.Sum(sale => (decimal?)sale.ValueCopper);
                long? total = group.All(sale => sale.ValueCopper.HasValue) && value <= SellValuation.MaxSafeCopper ? (long?)value : null;
                return new SpaceAction(group.Key.Kind, itemId, name, group.Sum(sale => (long)sale.Quantity), group.Count(),
                    null, total, group.Key.Source, group.Key.ObservedAt);
            });

    static SaleEvidence? Sale(SpaceStack stack, SellAdvice hint, ItemInfoObservation? item)
    {
        var quantity = stack.Item.Quantity;
        if (hint is { Decision: SellDecision.Post, Auction: { IsFixture: false } quote } && stack.Item.Bound == false)
            return new("post", quantity, hint.ProceedsCopper, quote.Provider, quote.ObservedAt);

        if (item is { Quality: 0 } && Junk(stack.Item, hint, item) is { } junk) return junk;
        return hint is { Decision: SellDecision.Vendor, Vendor: { } vendor, ProceedsCopper: { } value }
            ? new("vendor", quantity, value, vendor.Source, vendor.RecordedAt) : null;
    }

    static SaleEvidence? Junk(ObservedItem stack, SellAdvice hint, ItemInfoObservation item)
    {
        var unit = stack.VendorSellCopper ?? item.VendorSellCopper ?? hint.Vendor?.UnitCopper;
        if (unit is not > 0 || unit.Value > SellValuation.MaxSafeCopper / stack.Quantity) return null;
        var (source, at) = stack.VendorSellCopper.HasValue ? (hint.StockSource ?? "bag-stack", hint.StockObservedAt)
            : item.VendorSellCopper.HasValue ? ("item-catalog", (DateTimeOffset?)item.ObservedAt)
            : (hint.Vendor?.Source, hint.Vendor?.RecordedAt);
        return new("junk", stack.Quantity, unit.Value * stack.Quantity, source, at);
    }

    static int Priority(string kind) => kind switch
    {
        "consolidate" => 0,
        "mail" => 1,
        "junk" or "vendor" => 2,
        "post" => 3,
        "bank" => 4,
        _ => 5
    };

    sealed record SaleEvidence(string Kind, int Quantity, long? ValueCopper, string? Source, DateTimeOffset? ObservedAt);
}
