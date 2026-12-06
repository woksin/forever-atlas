using System.Reactive.Linq;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.Watching;

/// <summary>A priced comparison, not a prediction of proceeds or a reason to pay more for the purchase.</summary>
public record DealWatchResale(string ReferenceBasis, long ReferenceCopper, int CutBasisPoints, long? DepositCopper, long MarginCopper);

/// <summary>One item's imported minimum, never an executable listing. None of the sources verifies posting time.</summary>
public record DealWatchSignal(string Key, int ItemId, string? ItemName, string Source, DateTimeOffset ScanTime, bool InferredTime,
    bool IsStale, bool IsFixture, long AskCopper, long CeilingCopper, long? ReferenceCopper, long? StackQuantity, BuyRule Rule, DealWatchResale? Resale);

/// <summary>Workspace-only, local watch signals. The only shared data allowed here is the labelled demo fixture, in demo markets.</summary>
[ReadModel]
public record DealWatch(int MaxScanAgeHours, DealWatchSignal[] Signals, int HiddenSignals)
{
    const int MaximumSignals = 100;
    static readonly DealWatch _empty = new(DealThresholds.Default.MaxScanAgeHours, [], 0);

    public static ISubject<DealWatch> DealWatchInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, TimeProvider clock) =>
        models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() is { IsDeleted: false } workspace && marketKey is { Value.Length: > 0 }
                ? Observe(workspace, marketKey, models, clock) : Observable.Return(_empty))
            .Switch().AsLiveQuery();

    static IObservable<DealWatch> Observe(WorkspaceContents workspace, MarketKey market, IReadModels models, TimeProvider clock)
    {
        var fixture = AlertRules.IsFixtureMarket(market);
        if (fixture && !workspace.IsDemo) return Observable.Return(_empty);
        var id = workspace.Id;
        var dealId = DealPreferencesId.For(id);
        var sellId = SellPreferencesId.For(id);
        var scope = new WatchScope(id, market, fixture, models);
        return models.Observe<BuyRuleSettings>(row => row.Id == dealId)
            .Select(settings => settings.SingleOrDefault()?.Rules is { Length: > 0 } rules
                ? Observable.CombineLatest(scope.Scans(),
                    models.Observe<DealPreferences>(row => row.Id == dealId),
                    models.Observe<ItemInfo>(row => row.WorkspaceId == id),
                    models.Observe<SellPreferences>(row => row.Id == sellId),
                    (scans, deal, items, sell) => Observable.FromAsync(() => scope.Compose(rules, new(scans, items,
                        deal.SingleOrDefault()?.Thresholds ?? DealThresholds.Default, sell.SingleOrDefault() ?? SellPreferences.Empty(sellId)),
                        clock.GetUtcNow())))
                    .Switch().Select(result => UntilStale(result.Signals, result.MaxScanAgeHours, clock)).Switch()
                : Observable.Return(_empty))
            .Switch();
    }

    sealed record Evidence(IEnumerable<WatchScan> Scans, IEnumerable<ItemInfo> Catalog, DealThresholds Thresholds, SellPreferences Sell);

    sealed record WatchScope(WorkspaceId Workspace, MarketKey Market, bool Fixture, IReadModels Models)
    {
        internal IObservable<IEnumerable<WatchScan>> Scans() => Fixture
            ? Models.Observe<ItemSourceObservations>(row => row.MarketKey == Market)
                .Select(rows => rows.Select(row => new WatchScan(row.ItemId, row.Sources)))
            : Models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == Workspace && row.MarketKey == Market)
                .Select(rows => rows.Select(row => new WatchScan(row.ItemId, row.Sources)));

        internal async Task<DealWatch> Compose(BuyRule[] rules, Evidence evidence, DateTimeOffset now)
        {
            var byScope = rules.ToDictionary(rule => rule.Scope);
            var items = evidence.Catalog.ToDictionary(row => row.Observation.ItemId, row => row.Observation);
            var matches = evidence.Scans.Select(scan =>
            {
                var item = items.GetValueOrDefault(scan.ItemId);
                var rule = PostingRuleScope.FindRule(byScope, scan.ItemId, item);
                return rule is null ? null : scan.Match(rule, item?.Name, Fixture, now);
            }).OfType<WatchMatch>().ToArray();
            var fees = matches.Any(match => match.Resale is not null)
                ? await AuctionFeeEstimates.Load(Workspace, evidence.Sell, Models, now, evidence.Catalog) : null;
            return new(evidence.Thresholds.MaxScanAgeHours, [.. matches.Select(match => match.WithResale(Market, fees))], 0);
        }
    }

    static IObservable<DealWatch> UntilStale(DealWatchSignal[] signals, int hours, TimeProvider clock) => Observable.Defer(() =>
    {
        var now = clock.GetUtcNow();
        var maxAge = TimeSpan.FromHours(hours);
        var latest = signals.Select(signal => signal with { IsStale = signal.InferredTime || now - signal.ScanTime >= maxAge })
            .OrderBy(signal => signal.IsStale).ThenByDescending(signal => signal.CeilingCopper - signal.AskCopper)
            .ThenByDescending(signal => signal.ScanTime).ThenBy(signal => signal.ItemId).ToArray();
        var initial = Observable.Return(new DealWatch(hours, latest.Take(MaximumSignals).ToArray(), Math.Max(0, latest.Length - MaximumSignals)));
        var next = latest.Where(signal => !signal.IsStale).MinBy(signal => signal.ScanTime);
        return next is null ? initial : initial.Concat(Observable.FromAsync(cancellationToken => Task.Delay(next.ScanTime + maxAge - now, clock, cancellationToken))
            .SelectMany(_ => UntilStale(signals, hours, clock)));
    });
}
