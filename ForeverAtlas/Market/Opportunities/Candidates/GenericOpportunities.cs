using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Backtesting;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Candidates;

/// <summary>Local UI query service. No MCP/advisor path reads the candidate projection.</summary>
public sealed class GenericOpportunities
{
    const int PageSize = 25;
    const int MaxPage = 10_000;
    readonly MarketAnalyticsStore _analytics;
    readonly CandidateStore _store;
    readonly IMarketFeatures _features;
    readonly IBookHistory _history;
    readonly OpportunityFixtureSource _fixture;
    readonly IReadModels _models;
    readonly TimeProvider _clock;
    readonly OpportunityBacktests _backtests;

    internal GenericOpportunities(MarketAnalyticsStore analytics, CandidateStore store, IMarketFeatures features, IBookHistory history,
        OpportunityFixtureSource fixture, IReadModels models, TimeProvider clock, OpportunityBacktests backtests)
    {
        _analytics = analytics;
        _store = store;
        _features = features;
        _history = history;
        _fixture = fixture;
        _models = models;
        _clock = clock;
        _backtests = backtests;
    }

    internal async Task<GenericOpportunityPage> Find(WorkspaceId workspace, MarketKey market, int page, string? strategy, string? sort,
        string? candidateId, string? expectedVersion, HttpContext? http, CancellationToken cancellationToken)
    {
        if (http?.Request is not { } request || !ProviderDestination.IsLoopbackHost(request.Host.Host.ToLowerInvariant()) ||
            !LocalRequest.IsSameOrigin(request, requireOrigin: false)) return Empty(OpportunityStatus.Blocked, "LocalOnly");
        if (workspace is null || workspace == WorkspaceId.NotSet || market?.Value is not { Length: > 0 and <= 120 } ||
            page is < 0 or >= MaxPage || strategy is { Length: > 32 } || sort is not (null or "Newest" or "Discount" or "Gap") ||
            candidateId is { Length: > 74 } || expectedVersion is { Length: > 36 } || (candidateId is null && expectedVersion is not null))
            return Empty(OpportunityStatus.Blocked, nameof(OpportunityReason.InvalidInputs));

        MarketItemId? item = null;
        if (candidateId is not null)
        {
            var parts = candidateId.Split('~');
            if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "D", out var id) || id == Guid.Empty || !IsStrategy(parts[1]))
                return Empty(OpportunityStatus.Blocked, nameof(OpportunityReason.InvalidInputs));
            item = new(id);
        }
        if (strategy is not null && !IsStrategy(strategy)) return Empty(OpportunityStatus.Blocked, nameof(OpportunityReason.InvalidInputs));
        if (await _models.GetInstanceById<WorkspaceContents>(workspace.Value) is not { IsDeleted: false } contents)
            return Empty(OpportunityStatus.Blocked, "WorkspaceUnavailable");

        IReadOnlyList<OpportunityCandidate> rows;
        if (contents.IsDemo)
            rows = DemoCandidates(workspace, market, item);
        else
        {
            if (!_analytics.IsAvailable) return Empty(OpportunityStatus.Unknown, "AnalyticsUnavailable");
            if (!await _store.RefreshGate.WaitAsync(0, cancellationToken)) return Empty(OpportunityStatus.Unknown, "RefreshBusy");
            try
            {
                rows = await WorkspaceCandidates(workspace, market, item, cancellationToken);
            }
            finally
            {
                _store.RefreshGate.Release();
            }
        }

        if (candidateId is not null)
        {
            var selected = rows.SingleOrDefault(row => row.Id == candidateId);
            if (selected is null || expectedVersion is not null && selected.Version != expectedVersion)
                return Empty(OpportunityStatus.Stale, "CandidateChanged");
            var calibration = await _backtests.Describe(selected, cancellationToken);
            return new(nameof(OpportunityStatus.Available), null, [selected with { Calibration = calibration }], false);
        }
        var filtered = rows.Where(row => strategy is null || row.Strategy == strategy);
        var ordered = sort switch
        {
            "Discount" => filtered.OrderByDescending(row => row.DiscountPercent),
            "Gap" => filtered.OrderByDescending(row => row.Acquisition?.GapPercent),
            _ => filtered.OrderByDescending(row => row.Evidence.ObservedAt)
        };
        var window = ordered.ThenBy(row => row.Id, StringComparer.Ordinal).Skip(page * PageSize).Take(PageSize + 1).ToArray();
        return new(nameof(OpportunityStatus.Available), null, window.Take(PageSize).ToArray(), window.Length > PageSize && page < MaxPage - 1);
    }

    IReadOnlyList<OpportunityCandidate> DemoCandidates(WorkspaceId workspace, MarketKey market, MarketItemId? item) => _fixture.Books
        .Where(entry => entry.Book.Market == market && (item is null || entry.Book.Item == item))
        .SelectMany(entry => CandidateGenerator.Generate(workspace, entry.Book, null, entry.AsOf, isFixture: true)
            .Select(row => row with { ItemName = entry.Sample })).ToArray();

    async Task<IReadOnlyList<OpportunityCandidate>> WorkspaceCandidates(WorkspaceId workspace, MarketKey market, MarketItemId? item,
        CancellationToken cancellationToken)
    {
        if (market == FixtureMarketProvider.HordeMarketKey || market == FixtureMarketProvider.AllianceMarketKey) return [];
        IReadOnlyList<MarketFeatureSnapshot> features = item is null ? await _features.LatestForMarket(workspace, market, cancellationToken) :
            await _features.Latest(workspace, market, item, cancellationToken) is { } feature ? [feature] : [];
        var now = _clock.GetUtcNow();
        var rows = new List<OpportunityCandidate>();
        foreach (var snapshot in features.Where(snapshot => snapshot.Regime != MarketRegime.SourceOutage))
        {
            var latest = await _history.ForItem(workspace, market, snapshot.Item, snapshot.Lineage.NewestObservedAt, cancellationToken);
            var book = latest.FirstOrDefault(book => book.Evidence.ObservedAt == snapshot.Lineage.NewestObservedAt &&
                snapshot.Lineage.Sources.Contains(book.Evidence.Source) && book.Evidence.SnapshotId == snapshot.Lineage.SnapshotIds.LastOrDefault());
            if (book is not null) rows.AddRange(CandidateGenerator.Generate(workspace, book, snapshot, now, isFixture: false));
        }

        var published = await _store.Publish(workspace, market, item, rows, cancellationToken);
        if (published.Count == 0) return [];
        var scans = await _models.Current<WorkspaceItemScan>(scan => scan.WorkspaceId == workspace && scan.MarketKey == market);
        var byItem = scans.ToDictionary(scan => MarketItemId.For(market, scan.ItemId), scan => scan.ItemId);
        var catalog = await _models.Current<ItemInfo>(info => info.WorkspaceId == workspace);
        var names = catalog.ToDictionary(info => info.Observation.ItemId, info => info.Observation.Name);
        now = _clock.GetUtcNow();
        return published.Where(row => row.Evidence.ValidUntil > now).Select(row => byItem.TryGetValue(row.ItemId, out var number)
            ? row with { ItemNumber = number, ItemName = names.GetValueOrDefault(number) } : row).ToArray();
    }

    static bool IsStrategy(string value) => Enum.TryParse<StrategyType>(value, out var parsed) && parsed.ToString() == value && Enum.IsDefined(parsed);

    static GenericOpportunityPage Empty(OpportunityStatus status, string reason) => new(status.ToString(), reason, [], false);
}

internal static class CandidateServices
{
    internal static IServiceCollection AddOpportunityCandidates(this IServiceCollection services)
    {
        services.AddSingleton<CandidateStore>();
        services.AddSingleton<BacktestStore>();
        services.AddSingleton<OpportunityBacktests>();
        services.AddTransient(provider => new GenericOpportunities(provider.GetRequiredService<MarketAnalyticsStore>(),
            provider.GetRequiredService<CandidateStore>(), provider.GetRequiredService<IMarketFeatures>(), provider.GetRequiredService<IBookHistory>(),
            provider.GetRequiredService<OpportunityFixtureSource>(), provider.GetRequiredService<IReadModels>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<OpportunityBacktests>()));
        return services;
    }
}
