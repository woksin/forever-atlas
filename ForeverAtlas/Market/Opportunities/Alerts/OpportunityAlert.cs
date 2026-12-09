using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Alerts;

/// <summary>A fresh watched ask meeting a copper threshold. It does not establish executable depth or a profitable trade.</summary>
[ReadModel]
public record OpportunityAlert(string Key, string SubjectKey, MarketKey MarketKey, int ItemId, string? ItemName,
    long AskCopper, string Direction, ProviderId Source, DateTimeOffset ObservedAt, DateTimeOffset ValidUntil)
{
    // Imported scans have no guaranteed provider cadence. Use the 15-minute floor, not the research retention lifetime.
    static readonly TimeSpan _freshFor = TimeSpan.FromMinutes(15);

    public static ISubject<IEnumerable<OpportunityAlert>> OpportunityAlertsForWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() is { IsDeleted: false, IsDemo: false }
                ? Observe(workspaceId, models, clock) : Observable.Return(Enumerable.Empty<OpportunityAlert>()))
            .Switch().AsLiveQuery();

    internal static async Task<OpportunityAlert[]> Read(WorkspaceId workspace, MarketKey market, IReadModels models, TimeProvider clock)
    {
        var watches = await models.Current<WatchlistEntry>(row => row.WorkspaceId == workspace && row.MarketKey == market);
        if (!watches.Any(AlertRules.HasThreshold)) return [];
        var scans = await models.Current<WorkspaceItemScan>(row => row.WorkspaceId == workspace && row.MarketKey == market);
        var dismissals = await models.Current<AlertDismissals>(row => row.WorkspaceId == workspace && row.MarketKey == market);
        var items = await models.Current<ItemInfo>(row => row.WorkspaceId == workspace);
        return Compose(watches, scans, dismissals, items, clock.GetUtcNow()).ToArray();
    }

    static IObservable<IEnumerable<OpportunityAlert>> Observe(WorkspaceId workspace, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<WatchlistEntry>(row => row.WorkspaceId == workspace),
            models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == workspace),
            models.Observe<AlertDismissals>(row => row.WorkspaceId == workspace),
            models.Observe<ItemInfo>(row => row.WorkspaceId == workspace),
            (watches, scans, dismissals, items) => Compose(watches, scans, dismissals, items, clock.GetUtcNow()).ToArray())
            .Select(alerts => UntilExpiry(alerts, clock)).Switch();

    internal static IObservable<IEnumerable<OpportunityAlert>> UntilExpiry(OpportunityAlert[] alerts, TimeProvider clock) =>
        Observable.Defer(() =>
        {
            var now = clock.GetUtcNow();
            var current = alerts.Where(alert => alert.ValidUntil > now).ToArray();
            var initial = Observable.Return<IEnumerable<OpportunityAlert>>(current);
            if (current.Length == 0) return initial;
            var nextExpiry = current.Min(alert => alert.ValidUntil);
            return initial.Concat(Observable.FromAsync(cancellationToken => Task.Delay(nextExpiry - now, clock, cancellationToken))
                .SelectMany(_ => UntilExpiry(current, clock)));
        });

    static IEnumerable<OpportunityAlert> Compose(IEnumerable<WatchlistEntry> watches, IEnumerable<WorkspaceItemScan> scans,
        IEnumerable<AlertDismissals> dismissals, IEnumerable<ItemInfo> items, DateTimeOffset now)
    {
        var quotes = scans.ToDictionary(row => row.Id);
        var dismissed = dismissals.ToDictionary(row => row.Id);
        var names = items.ToDictionary(row => row.Observation.ItemId, row => row.Observation.Name);
        foreach (var watch in watches.Where(AlertRules.HasThreshold))
        {
            var id = WorkspaceScanItemId.For(watch.WorkspaceId, watch.MarketKey, watch.ItemId);
            if (quotes.TryGetValue(id, out var scan) && Qualify(watch, scan, dismissed.GetValueOrDefault(watch.Id)?.Real,
                names.GetValueOrDefault(watch.ItemId), now) is { } alert) yield return alert;
        }
    }

    internal static OpportunityAlert? Qualify(WatchlistEntry watch, WorkspaceItemScan scan, AlertDismissal? dismissal,
        string? name, DateTimeOffset now)
    {
        if (!Matches(watch, scan) || AlertRules.IsFixtureMarket(watch.MarketKey)) return null;
        var latest = scan.Sources.Where(IsReal)
            .OrderByDescending(source => source.ObservedAt).ThenBy(source => source.ProviderId.Value, StringComparer.Ordinal)
            .FirstOrDefault();
        if (latest is null || !IsFreshAsk(latest, now) || IsDismissed(latest.ObservedAt, dismissal, now)) return null;
        var ask = latest.MinAskCopper!.Value;

        var direction = ask <= watch.AlertBelowCopper ? "below" : ask >= watch.AlertAboveCopper ? "above" : null;
        if (direction is null) return null;
        var subject = $"{watch.Id.Value:N}:{direction}";
        var key = string.Create(CultureInfo.InvariantCulture, $"{subject}:{latest.ObservedAt.UtcTicks}");
        return new(key, subject, watch.MarketKey, watch.ItemId, name, ask, direction, latest.ProviderId,
            latest.ObservedAt, latest.ObservedAt + _freshFor);
    }

    static bool Matches(WatchlistEntry watch, WorkspaceItemScan scan) =>
        scan.WorkspaceId == watch.WorkspaceId && scan.MarketKey == watch.MarketKey && scan.ItemId == watch.ItemId;

    static bool IsReal(AuctionSourceObservation source) =>
        OwnScanSources.Includes(source.ProviderId, source.IsFixture, false) &&
        SourceRights.CanPersist(source.ProviderId, SourceCapabilities.ItemSummary);

    static bool IsFreshAsk(AuctionSourceObservation source, DateTimeOffset now) =>
        source is { FactType: FactTypes.Observed, MinAskCopper: > 0 and <= VendorFloorQuote.MaxSafeCopper, Quantity: null or > 0 } &&
        source.ObservedAt > DateTimeOffset.UnixEpoch && source.ObservedAt <= source.RetrievedAt && source.RetrievedAt <= now &&
        now - source.ObservedAt < _freshFor;

    static bool IsDismissed(DateTimeOffset observedAt, AlertDismissal? dismissal, DateTimeOffset now) =>
        dismissal?.SnoozedUntil > now || dismissal?.Covers(observedAt) == true;
}
