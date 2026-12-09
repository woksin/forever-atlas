using System.Reactive.Linq;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.AlertInbox;

/// <summary>A watched threshold and the evidence (if any) for its current status.</summary>
[ReadModel]
public record WatchlistAlert(
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    long? BelowCopper,
    long? AboveCopper,
    long? AskCopper,
    DateTimeOffset? ObservedAt,
    string? ObservationKey,
    ProviderId? ProviderId,
    string? FactType,
    string? Confidence,
    bool IsFixture,
    AlertState State,
    DateTimeOffset? SnoozedUntil)
{
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<WatchlistAlert>> AlertsInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted),
                WatchlistEntry.WatchlistInMarket(workspaceId, marketKey, rm),
                ItemPrice.ObservePricesInMarket(marketKey, rm),
                rm.Observe<AlertDismissals>(state => state.WorkspaceId == workspaceId && state.MarketKey == marketKey),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (workspaces, entries, prices, dismissals, _) => workspaces.FirstOrDefault() is { } workspace
                    ? Evaluate(entries, workspace.IsDemo ? prices.Where(AlertRules.IsFixture) : prices, dismissals, clock.GetUtcNow())
                    : Array.Empty<WatchlistAlert>())
            .AsLiveQuery();

    static IEnumerable<WatchlistAlert> Evaluate(
        IEnumerable<WatchlistEntry> entries, IEnumerable<ItemPrice> prices, IEnumerable<AlertDismissals> dismissals, DateTimeOffset now)
    {
        var byItem = prices.ToDictionary(price => price.ItemId);
        var byEntry = dismissals.ToDictionary(state => state.Id);
        return [.. entries.Where(AlertRules.HasThreshold)
            .Select(entry => ToAlert(entry, byItem.GetValueOrDefault(entry.ItemId), byEntry.GetValueOrDefault(entry.Id), now))
            .OrderBy(alert => alert.State)
            .ThenBy(alert => alert.ItemName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(alert => alert.ItemId)];
    }

    static WatchlistAlert ToAlert(WatchlistEntry entry, ItemPrice? price, AlertDismissals? dismissals, DateTimeOffset now)
    {
        var isFixture = price is null ? AlertRules.IsFixtureMarket(entry.MarketKey) : AlertRules.IsFixture(price);
        var dismissal = dismissals?.For(isFixture);
        return new(entry.WorkspaceId, entry.MarketKey, entry.ItemId, price?.ItemName ?? $"Item #{entry.ItemId}",
            entry.AlertBelowCopper, entry.AlertAboveCopper, price?.AskCopper, price?.ObservedAt,
            price is null ? null : AlertRules.ObservationKey(price), price?.ProviderId, price?.FactType, price?.Confidence,
            isFixture, AlertRules.State(entry, price, dismissal, now), dismissal?.SnoozedUntil);
    }
}
