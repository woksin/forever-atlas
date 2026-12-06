using System.Numerics;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Pricing;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Inventory.Valuation.CostBasis;

internal static class AcquisitionCosts
{
    // Keep integral amounts exact through the browser's JSON number representation.
    internal const long MaxExactCopper = 9_007_199_254_740_991;

    internal static ItemCostBasis ForItem(ItemCostBasis item, LedgerLine[] lines, IEnumerable<FarmSessionView> sessions, IEnumerable<SavedPlan> plans)
    {
        var counted = lines.Where(LedgerMath.IsCounted).ToArray();
        var purchases = counted.Where(line => line.ItemId is > 0 && line.Category == LedgerCategory.Purchase &&
                line.Origin is LedgerOrigin.AuctionMail or LedgerOrigin.Journalator or LedgerOrigin.MarketTrade)
            .ToLookup(line => line.ItemId!.Value);
        var farmCosts = counted.Where(line => line.FarmCash is { Kind: FarmCashKind.Cost, Amount.Value: > 0 })
            .ToLookup(line => line.OriginId);
        Batch[] batches =
        [
            .. purchases[item.ItemId].Select(Purchase),
            .. Farmed(item.ItemId, sessions, farmCosts),
            .. plans.Where(plan => !plan.IsRestored && plan.CompletedSteps.Length > 0)
                .SelectMany(plan => CraftBatches(item.ItemId, plan, purchases))
        ];

        return item with
        {
            AverageUnitCopper = Average(batches),
            Sources = [.. batches.GroupBy(batch => batch.Source).Select(source =>
                new AcquisitionSourceSummary(source.Key, source.Count(), source.Count(batch => !batch.IsPriced), Average(source)))]
        };
    }

    static Batch Purchase(LedgerLine line) => new(line.Origin switch
    {
        LedgerOrigin.AuctionMail => "auctionMail",
        LedgerOrigin.Journalator => "journalator",
        _ => "marketTrade"
    }, line.ItemQuantity, line.SignedCopper < 0 ? -(BigInteger)line.SignedCopper : null);

    static IEnumerable<Batch> Farmed(int itemId, IEnumerable<FarmSessionView> sessions, ILookup<Guid, LedgerLine> farmCosts)
    {
        foreach (var session in sessions.Where(session => !session.IsSample && session.State == FarmSessionState.Ended &&
                     session.Source is FarmSessionSource.Manual or FarmSessionSource.AddonTelemetry))
        {
            var dropped = session.Loot.Where(line => line.Quantity > 0).ToArray();
            var item = dropped.FirstOrDefault(line => line.ItemId == itemId);
            if (item is null) continue;

            var cost = farmCosts[session.Id.Value].Aggregate(BigInteger.Zero, (sum, line) => sum - line.SignedCopper);
            yield return new("farm", item.Quantity, FarmShare(session, item, dropped, cost));
        }
    }

    static BigInteger? FarmShare(FarmSessionView session, FarmLootView item, FarmLootView[] dropped, BigInteger cost)
    {
        if (cost <= 0) return null;
        if (dropped.Length == 1) return cost;

        // Valuation divides actual expense; a market or vendor value is not itself an acquisition cost.
        if (session.PriceTableVersion is null or ReferencePriceTable.Version || dropped.Any(line => line.UnitEstimateCopper is not > 0)) return null;
        var totalValue = dropped.Aggregate(BigInteger.Zero, (sum, line) => sum + LootWeight(line));
        return RoundUp(cost * LootWeight(item), totalValue);
    }

    static BigInteger LootWeight(FarmLootView loot) => (BigInteger)loot.Quantity * loot.UnitEstimateCopper!.Value;

    static IEnumerable<Batch> CraftBatches(int itemId, SavedPlan plan, ILookup<int, LedgerLine> purchases)
    {
        var craftIndex = plan.Snapshot.Plan.Shopping.Count() + plan.Snapshot.Plan.Transfers.Count();
        var inputs = (plan.StepInputs ?? []).ToLookup(input => input.StepIndex);
        var completed = plan.CompletedSteps.ToHashSet();
        foreach (var craft in plan.Snapshot.Plan.CraftSteps)
        {
            var step = craftIndex++;
            if (!completed.Contains(step) || craft.CatalogSource != "observed") continue;
            if (craft.ObservedOutput is not { Units: > 0 } output || output.ItemId != itemId) continue;

            yield return new("craft", output.Units, ReagentCost(inputs[step], purchases, plan.SnapshotAt, itemId));
        }
    }

    static BigInteger? ReagentCost(IEnumerable<PlanStepInput> inputs, ILookup<int, LedgerLine> purchases, DateTimeOffset asOf, int outputItemId)
    {
        var reagents = inputs.ToArray();
        if (reagents.Length == 0 || reagents.Any(input => input.Quantity <= 0 || input.ItemId == outputItemId)) return null;
        var total = BigInteger.Zero;
        foreach (var reagent in reagents.GroupBy(input => input.ItemId))
        {
            var history = purchases[reagent.Key].Where(line => line.At <= asOf).Select(Purchase);
            if (Totals(history) is not { } basis) return null;
            var used = reagent.Aggregate(BigInteger.Zero, (units, input) => units + input.Quantity);
            total += RoundUp(basis.Copper * used, basis.Units);
        }
        return total;
    }

    static (BigInteger Copper, BigInteger Units)? Totals(IEnumerable<Batch> batches)
    {
        var units = BigInteger.Zero;
        var copper = BigInteger.Zero;
        foreach (var batch in batches)
        {
            if (!batch.IsPriced) return null;
            units += batch.Units!.Value;
            copper += batch.Copper!.Value;
        }
        return units > 0 ? (copper, units) : null;
    }

    static long? Average(IEnumerable<Batch> batches)
    {
        if (Totals(batches) is not { } total) return null;
        var unit = RoundUp(total.Copper, total.Units);
        return unit <= MaxExactCopper ? (long)unit : null;
    }

    static BigInteger RoundUp(BigInteger amount, BigInteger units) => (amount + units - 1) / units;

    sealed record Batch(string Source, long? Units, BigInteger? Copper)
    {
        internal bool IsPriced => Units is > 0 && Copper is not null;
    }
}
