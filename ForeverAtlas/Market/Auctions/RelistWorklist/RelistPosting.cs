using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Auctions.RelistWorklist;

internal static class RelistPosting
{
    internal static async Task<RelistEntry[]> Add(RelistingContext request, RelistEntry[] rows, IReadModels models)
    {
        var (workspace, preferences, clock, now) = request;
        if (rows.Length == 0 || preferences?.PostingRules is not { Length: > 0 }) return rows;
        var targets = rows.Where(row => !row.Listing.IsDemo && row.Listing.MarketKey is not null).ToArray();
        if (targets.Length == 0) return rows;
        var snapshot = await AccountSnapshot.Load(workspace, models, clock);
        var catalog = await models.Current<ItemInfo>(item => item.WorkspaceId == workspace);
        var evidence = await PostingEvidence.Load(preferences, workspace, snapshot with { Now = now },
            targets.Select(row => (row.Listing.MarketKey!.Value, row.Listing.ItemId)), models, catalog);
        var fees = await AuctionFeeEstimates.Load(workspace, preferences, models, now, catalog);
        return [.. rows.Select(row => row with { Posting = Suggest(row, evidence, fees, preferences, now) })];
    }

    static PostingSuggestion? Suggest(RelistEntry row, PostingEvidence evidence, AuctionFeeEstimates fees, SellPreferences preferences, DateTimeOffset now)
    {
        var item = row.Listing.ItemId;
        if (row.Listing.IsDemo || row.Listing.MarketKey is not { } market || evidence.RuleFor(item) is not { } rule) return null;
        var ask = row.Ask;
        var stack = evidence.StackFor(rule, item);
        var quote = ask is null ? null : new SellQuote(ask.UnitCopper, null, "", ask.ProviderId.Value, ask.FactType,
            ask.Confidence ?? "", ask.ObservedAt, ask.IsFixture, ask.Listings, ask.AvailableQuantity);
        var threshold = preferences.Threshold;
        // Require both the listing view's comparability window and the player's selling evidence threshold.
        var comparable = ask is not null && quote is not null && AuctionComparisonRules.IsRecent(ask.ObservedAt, now) &&
            SellValuation.RejectQuote(quote, false, now, TimeSpan.FromHours(threshold.MaxAgeHours)) is null &&
            SellValuation.Rank(quote.Confidence) >= SellValuation.Rank(threshold.MinimumConfidence);
        var vendor = preferences.VendorPrices.FirstOrDefault(price => price.Market?.Value == market.Value && price.ItemId?.Value == item && price.RecordedAt <= now)?.UnitCopper;
        var floor = evidence.FloorFor(rule, market.Value, item, vendor);
        return PostingSuggestion.Evaluate(rule, stack, quote, comparable, floor?.UnitCopper, fees.For(market.Value, item, stack, vendor));
    }
}

internal readonly record struct RelistingContext(WorkspaceId Workspace, SellPreferences? Preferences, TimeProvider Clock, DateTimeOffset Now);
