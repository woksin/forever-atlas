using System.Globalization;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Staleness;

namespace ForeverAtlas.Market.Watchlist;

internal static class AlertRules
{
    // Two fixture snapshot intervals, matching the Market price freshness display.
    static readonly TimeSpan _freshFor = StalenessLimits.MarketFresh;
    internal static readonly TimeSpan SnoozeFor = TimeSpan.FromHours(24);

    internal static bool HasThreshold(WatchlistEntry entry) => entry.AlertBelowCopper is not null || entry.AlertAboveCopper is not null;

    internal static bool IsFixtureMarket(MarketKey marketKey) =>
        marketKey == FixtureMarketProvider.AllianceMarketKey || marketKey == FixtureMarketProvider.HordeMarketKey;

    internal static bool IsFixture(ItemPrice price) => price.IsFixture || price.FactType == FactTypes.Fixture;

    // The stream ID includes item and market. UTC ticks avoid rounding the observation time in the browser.
    internal static string ObservationKey(ItemPrice price) => string.Create(CultureInfo.InvariantCulture,
        $"{price.Id.Value:N}:{(IsFixture(price) ? "fixture" : "real")}:{price.ObservedAt.UtcTicks}");

    internal static AlertState State(WatchlistEntry entry, ItemPrice? price, AlertDismissal? dismissal, DateTimeOffset now)
    {
        if (price is null)
        {
            return AlertState.NoObservation;
        }

        if (price.ObservedAt > now)
        {
            return AlertState.FutureObservation;
        }

        // An inferred time is the latest the price can have been observed, not when it was: it is never recent enough to alert.
        if (now - price.ObservedAt > _freshFor || price.FactType == FactTypes.Inferred)
        {
            return AlertState.OldObservation;
        }

        if (price.AskCopper is not { } ask)
        {
            return AlertState.NoAsk;
        }

        if (!(ask <= entry.AlertBelowCopper || ask >= entry.AlertAboveCopper))
        {
            return AlertState.WithinThresholds;
        }

        if (dismissal?.SnoozedUntil > now)
        {
            return AlertState.Snoozed;
        }

        return dismissal?.Covers(price.ObservedAt) == true ? AlertState.Dismissed : AlertState.Triggered;
    }
}
