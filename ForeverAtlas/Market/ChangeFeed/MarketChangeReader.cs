using System.Diagnostics.CodeAnalysis;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.ChangeFeed;

/// <summary>Reads labelled observations without fetching, publishing or changing any market or workspace data.</summary>
public sealed class MarketChangeReader
{
    const int MaximumVisitDays = 30;
    const int MaximumItems = 200;
    const int MaximumRows = 50;

    readonly IReadModels _models;
    readonly IBookHistory _history;
    readonly TimeProvider _clock;
    readonly FeatureParameters _parameters;

    internal MarketChangeReader(IReadModels models, IBookHistory history, TimeProvider clock, IOptions<FeatureParameters> parameters)
    {
        _models = models;
        _history = history;
        _clock = clock;
        _parameters = parameters.Value;
    }

    internal async Task<MarketChangeDigest> Read(MarketOpening opening, HttpContext? http, CancellationToken cancellationToken)
    {
        if (!IsLocalRead(http) || !TryWindow(opening, out var window)) return Unavailable();

        // Both ends validate the workspace so an erasure during the read cannot return private rows.
        if (!await IsWorkspaceAvailable(window)) return Unavailable();
        var tracked = await TrackedItems(window, cancellationToken);
        var items = window.Fixture || tracked.Length == 0 ? tracked : await RecentlyObservedItems(window, tracked, cancellationToken);
        var changes = await StaleSources(window);
        foreach (var item in items.Take(MaximumItems))
        {
            cancellationToken.ThrowIfCancellationRequested();
            changes.AddRange(await ItemChanges(window, item, cancellationToken));
        }

        if (!await IsWorkspaceAvailable(window)) return Unavailable();
        var rows = changes.OrderByDescending(row => row.ChangedAt).ThenBy(row => row.ItemId)
            .ThenBy(row => row.Source, StringComparer.Ordinal).ThenBy(row => row.Kind, StringComparer.Ordinal).Take(MaximumRows).ToArray();
        return new(rows, window.From, window.Fixture, window.Clipped || items.Length > MaximumItems || changes.Count > MaximumRows, false);
    }

    static MarketChangeDigest Unavailable() => new([], null, false, false, true);

    static bool IsLocalRead(HttpContext? http) => http?.Request is { } request &&
        ProviderDestination.IsLoopbackHost(request.Host.Host.ToLowerInvariant()) && LocalRequest.IsSameOrigin(request, requireOrigin: false);

    bool TryWindow(MarketOpening opening, [NotNullWhen(true)] out FeedWindow? window)
    {
        window = null;
        if (opening.Workspace is null || opening.Workspace == WorkspaceId.NotSet || opening.Market?.Value is not { Length: > 0 and <= 120 })
            return false;
        if (!AuctionOutcomePeriod.TryVisitTime(opening.PreviousOpen, out var previous) || !AuctionOutcomePeriod.TryVisitTime(opening.CurrentOpen, out var to))
            return false;
        if (previous < DateTimeOffset.UnixEpoch || previous >= to || to > _clock.GetUtcNow()) return false;

        var earliest = to.AddDays(-MaximumVisitDays);
        var from = previous < earliest ? earliest : previous;
        var fixture = opening.Market == FixtureMarketProvider.HordeMarketKey || opening.Market == FixtureMarketProvider.AllianceMarketKey;
        window = new(opening.Workspace, opening.Market, from, to, fixture, from != previous);
        return true;
    }

    async Task<bool> IsWorkspaceAvailable(FeedWindow window) =>
        await _models.GetInstanceById<WorkspaceContents>(window.Workspace.Value) is { IsDeleted: false } contents && contents.IsDemo == window.Fixture;

    async Task<int[]> TrackedItems(FeedWindow window, CancellationToken cancellationToken)
    {
        var watched = await _models.Current<WatchlistEntry>(entry => entry.WorkspaceId == window.Workspace && entry.MarketKey == window.Market);
        cancellationToken.ThrowIfCancellationRequested();
        var account = await AccountSnapshot.Load(window.Workspace, _models, _clock);
        var scoped = account.Characters.Where(character => character.IsDemo == window.Fixture && OwnAuction.MarketOf(character) == window.Market)
            .Select(character => character.Id).ToHashSet();
        var held = account.Holdings.Where(holding => holding.Quantity > 0 && scoped.Contains(holding.CharacterId) && account.IsAvailableStock(holding))
            .Select(holding => holding.ItemId);
        return [.. watched.Select(entry => entry.ItemId).Order().Concat(held.Order()).Where(id => id > 0).Distinct()];
    }

    async Task<int[]> RecentlyObservedItems(FeedWindow window, int[] items, CancellationToken cancellationToken)
    {
        var observed = (await _history.ObservedItems(window.Workspace, window.Market, window.From, cancellationToken)).ToHashSet();
        return [.. items.Where(item => observed.Contains(MarketItemId.For(window.Market, item)))];
    }

    async Task<IEnumerable<MarketChange>> ItemChanges(FeedWindow window, int itemId, CancellationToken cancellationToken)
    {
        var item = MarketItemId.For(window.Market, itemId);
        // Replay a lead-in window for already-open episodes, with a separate baseline for that window.
        var since = window.From.AddDays(-2 * _parameters.BaselineDays).AddHours(-_parameters.MaximumGapHours);
        if (window.Fixture)
        {
            // The offline price fixture provides dated asks, not historical executable books.
            if (await _models.GetInstanceById<ItemSourceObservations>(item.Value) is not { } observed) return [];
            return observed.Sources.Where(source => source.IsFixture && source.ProviderId.Value == FixtureMarketProvider.Id)
                .SelectMany(source => ObservationChanges.AskMovement(itemId, source.ProviderId, source.Window
                    .Where(point => point.ObservedAt <= window.To).OrderBy(point => point.ObservedAt)
                    .Select(point => new AskPoint(point.ObservedAt, point.AskCopper))
                    .ToArray(), window.From, _parameters));
        }

        var books = await _history.ForItem(window.Workspace, window.Market, item, since, cancellationToken);
        return books.Where(book => book.Evidence.ObservedAt <= window.To && book.Evidence.RetrievedAt <= window.To &&
                book.Evidence.Source.Value is not (FixtureMarketProvider.Id or "market-reset-fixture") &&
                SourceRights.CanPersist(book.Evidence.Source, SourceCapabilities.DerivedPersistence))
            .GroupBy(book => book.Evidence.Source)
            .SelectMany(series => ObservationChanges.BookChanges(itemId, series.Key, series, window.From, _parameters));
    }

    async Task<List<MarketChange>> StaleSources(FeedWindow window)
    {
        var limit = (await _models.GetInstanceById<EvidenceAgeLimits>(window.Workspace.Value))?.Limits.MarketStale ?? EvidenceAgeLimitsSet.Defaults.MarketStale;
        var health = await _models.Current<SourceHealth>(row => row.MarketKey == window.Market && row.IsFixture == window.Fixture);
        var lastData = health.Where(row => !OwnScanSources.Includes(row.ProviderId, false, false) && row.LastSuccessAt <= window.To)
            .Select(row => (row.ProviderId, ObservedAt: row.LastDataAt, RetrievedAt: row.LastSuccessAt));
        if (!window.Fixture)
        {
            // Shared source health is not evidence of scans in this workspace.
            var scans = await _models.Current<WorkspaceItemScan>(row => row.WorkspaceId == window.Workspace && row.MarketKey == window.Market);
            lastData = lastData.Concat(scans.SelectMany(scan => scan.Sources)
                .Where(source => !source.IsFixture && source.FactType == FactTypes.Observed &&
                    OwnScanSources.Includes(source.ProviderId, false, false))
                .Select(source => (source.ProviderId, (DateTimeOffset?)source.ObservedAt, (DateTimeOffset?)source.RetrievedAt)));
        }

        return [.. lastData.GroupBy(source => source.ProviderId)
            .Select(source => source.OrderByDescending(row => row.ObservedAt).ThenBy(row => row.RetrievedAt).First())
            .SelectMany(source => ObservationChanges.SourceStaleness(source.ProviderId, source.ObservedAt, source.RetrievedAt, limit, window.From, window.To))];
    }

    sealed record FeedWindow(WorkspaceId Workspace, MarketKey Market, DateTimeOffset From, DateTimeOffset To, bool Fixture, bool Clipped);
}
