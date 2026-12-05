using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Auctions.RelistWorklist;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Gold.Committed;

internal static class RelistClaims
{
    internal static async Task<GoldClaim[]> Read(WorkspaceId workspace, CharacterDetail[] roster, IReadModels models, DateTimeOffset now)
    {
        var fees = (await SellPreferences.Load(workspace, models)).Fees.ToDictionary(fee => fee.Market, StringComparer.Ordinal);
        var asks = new Dictionary<(MarketKey, int), RetainedAsk?>();
        var claims = new List<GoldClaim>();
        foreach (var listing in roster.SelectMany(OwnAuction.ListingsOf))
        {
            if (RelistWorklist.ReasonFor(new(listing, null, AuctionComparison.NoAsk), now) is not null)
                claims.Add(Deposit(listing, null, fees));
            else if (await UndercuttingAsk(listing, asks, models, now) is { } ask)
                claims.Add(Deposit(listing, ask, fees));
        }
        return [.. claims];
    }

    static async Task<RetainedAsk?> UndercuttingAsk(OwnListing listing, Dictionary<(MarketKey, int), RetainedAsk?> asks,
        IReadModels models, DateTimeOffset now)
    {
        if (listing is { MarketKey: { } market, StackBuyoutCopper: > 0, ObservedAt: { } at } && AuctionComparisonRules.IsRecent(at, now))
        {
            if (!asks.TryGetValue((market, listing.ItemId), out var ask))
            {
                var price = await models.GetInstanceById<ItemPrice>(MarketItemId.For(market, listing.ItemId).Value);
                asks[(market, listing.ItemId)] = ask = price is null ? null
                    : new(price.ItemName, price.AskCopper, price.ObservedAt, price.ProviderId, price.FactType, price.IsFixture);
            }
            if (AuctionComparisonRules.Evaluate(listing, ask, now) == AuctionComparison.Undercut) return ask;
        }
        return null;
    }

    static GoldClaim Deposit(OwnListing listing, RetainedAsk? ask, IReadOnlyDictionary<string, SellFeeEvidence> fees)
    {
        var fee = listing.MarketKey is { } market ? fees.GetValueOrDefault(market.Value) : null;
        var evidence = new List<GoldClaimEvidence> { new("listing", listing.ObservedAt), new("depositSet", fee?.RecordedAt) };
        if (ask is not null) evidence.Add(new("price", ask.ObservedAt));
        return new($"relist:{listing.Key}", "relist", ask?.ItemName, listing.CharacterId, listing.ItemId, null,
            fee?.DepositCopper is { } deposit ? GoldCopperRange.Exactly(deposit) : null, [.. evidence]);
    }
}
