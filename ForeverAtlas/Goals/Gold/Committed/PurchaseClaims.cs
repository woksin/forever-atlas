using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Goals.Gold.Committed;

internal sealed class PurchaseClaims(WorkspaceContents workspace, IItemPriceLookup prices, DateTimeOffset now)
{
    internal async Task<GoldClaim[]> ReadRestock(IEnumerable<RestockProfile> effectiveProfiles,
        IReadOnlyDictionary<CharacterId, CharacterDetail> roster)
    {
        var restock = new List<GoldClaim>();
        var profiles = effectiveProfiles.Where(profile => roster.ContainsKey(profile.CharacterId));
        var markets = profiles.GroupBy(profile => OwnAuction.MarketOf(roster[profile.CharacterId]));
        foreach (var market in markets)
        {
            var needs = market.Select(profile => RestockShortfalls.Compare(profile, roster[profile.CharacterId], now)).ToArray();
            var itemIds = needs.SelectMany(need => need.Lines).Where(line => line.Shortfall is > 0).Select(line => line.ItemId).Distinct().ToArray();
            var quotes = market.Key is { } key && itemIds.Length > 0
                ? await prices.GetQuotes(key.Value, itemIds, workspace.Id)
                : new Dictionary<int, ItemPriceQuote>();
            restock.AddRange(needs.SelectMany(need => Restock(need, quotes)));
        }
        return [.. restock];
    }

    internal IEnumerable<GoldClaim> Crafts(IEnumerable<SavedPlan> plans, IReadOnlyDictionary<CharacterId, CharacterDetail> roster) =>
        plans.Where(PlanNeeds.IsUnfinished).SelectMany(plan => Craft(plan, roster));

    IEnumerable<GoldClaim> Restock(RestockCharacter need, IReadOnlyDictionary<int, ItemPriceQuote> quotes)
    {
        foreach (var line in need.Lines.Where(line => line.Shortfall != 0))
        {
            var quote = quotes.GetValueOrDefault(line.ItemId);
            yield return new($"restock:{need.CharacterId.Value}:{line.ItemId}", "restock", line.ItemName, need.CharacterId, line.ItemId, null,
                CostBand(line.Shortfall, quote),
                [new("restockSaved", need.SavedAt), new("bags", need.Bags.ObservedAt), new("bank", need.Bank.ObservedAt),
                    new(quote is { IsFixture: true } ? "fixturePrice" : "price", quote?.ObservedAt)]);
        }
    }

    GoldCopperRange? CostBand(long? quantity, ItemPriceQuote? quote)
    {
        if (quantity is not { } units || quote is not { AskCopper: > 0 and var ask, AvailableQuantity: > 0 and var depth }) return null;
        if (!CanPriceRestock(quote)) return null;

        var covered = Math.Min(units, depth);
        if (quote.ReferenceCopper is not > 0) return new((decimal)ask * covered, null);
        var reference = quote.ReferenceCopper.Value;
        return new((decimal)Math.Min(ask, reference) * covered, covered == units ? (decimal)Math.Max(ask, reference) * units : null);
    }

    bool CanPriceRestock(ItemPriceQuote quote) => (workspace.IsDemo || !quote.IsFixture) &&
        quote.ObservedAt is { } at && at <= now && now - at <= StalenessLimits.MarketStale;

    IEnumerable<GoldClaim> Craft(SavedPlan plan, IReadOnlyDictionary<CharacterId, CharacterDetail> roster)
    {
        var producer = plan.Snapshot.Plan.ProducerId ?? plan.Snapshot.Inputs.CrafterId;
        if (producer is not null && !roster.ContainsKey(producer)) yield break;

        var completed = plan.CompletedSteps.ToHashSet();
        foreach (var (line, step) in plan.Snapshot.Plan.Shopping.Select((line, index) => (line, index)))
        {
            if (completed.Contains(step)) continue;
            var fixtureVendor = line.Source == PriceBasis.Vendor;
            yield return new($"craft:{plan.Id.Value}:{step}", "craft", plan.Name?.Value ?? string.Empty, producer, line.ItemId, null, SavedCost(line, fixtureVendor),
                [new("planSaved", plan.SnapshotAt), new(fixtureVendor ? "fixturePrice" : "savedPrice", line.ObservedAt)]);
        }
    }

    // The saved production quote comes from the snapshot, not a new purchase recommendation.
    GoldCopperRange? SavedCost(ShoppingLine line, bool fixtureVendor) =>
        line.TotalCopper is { } total && (workspace.IsDemo || !fixtureVendor)
            ? new(total, line.UnknownRemainder == 0 ? total : null) : null;
}
