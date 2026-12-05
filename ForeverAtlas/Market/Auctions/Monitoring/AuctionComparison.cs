using ForeverAtlas.Staleness;

namespace ForeverAtlas.Market.Auctions.Monitoring;

public enum AuctionComparison
{
    UnknownMarket = 0,
    NoAsk = 1,
    UnverifiedAsk = 2,
    AskNotRecent = 3,
    NoBuyout = 4,
    ListingNotRecent = 5,
    Undercut = 6,
    NotUndercut = 7
}

internal static class AuctionComparisonRules
{
    // Use the watchlist's freshness window for both observations: a listing can have ended before its reported expiry.
    static readonly TimeSpan _freshFor = StalenessLimits.MarketFresh;

    internal static AuctionComparison Evaluate(OwnListing listing, RetainedAsk? ask, DateTimeOffset now)
    {
        if (listing.MarketKey is null) return AuctionComparison.UnknownMarket;
        if (ask is not { UnitCopper: > 0 }) return AuctionComparison.NoAsk;
        if (!IsReal(ask)) return AuctionComparison.UnverifiedAsk;
        if (!IsRecent(ask.ObservedAt, now)) return AuctionComparison.AskNotRecent;
        return CompareBuyout(listing, ask.UnitCopper.Value, now);
    }

    static AuctionComparison CompareBuyout(OwnListing listing, long unitAsk, DateTimeOffset now)
    {
        if (listing.StackBuyoutCopper is not { } buyout || buyout <= 0) return AuctionComparison.NoBuyout;
        if (listing.ObservedAt is not { } listedAt || !IsRecent(listedAt, now)) return AuctionComparison.ListingNotRecent;

        // Compare exact stack prices: rounding the own price per unit could hide a small undercut.
        return (decimal)unitAsk * listing.Quantity < buyout ? AuctionComparison.Undercut : AuctionComparison.NotUndercut;
    }

    internal static bool IsReal(RetainedAsk ask) => !ask.IsFixture && ask.FactType is FactTypes.Observed or FactTypes.Community or FactTypes.Official;

    internal static bool IsRecent(DateTimeOffset observedAt, DateTimeOffset now) => observedAt <= now && now - observedAt <= _freshFor;
}
